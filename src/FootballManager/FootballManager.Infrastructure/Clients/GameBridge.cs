using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FootballManager.Application.Exceptions;
using FootballManager.Infrastructure.Dtos;
using Microsoft.Extensions.Logging;

namespace FootballManager.Infrastructure.Clients;

// The HTTP side of the MCPFM plugin inside the game: queries go out, the game's values come back as JSON. The plugin is
// a generic pipe; which paths make up a player or a tactic lives in the clients using this.
internal sealed class GameBridge(IHttpClientFactory httpClientFactory, ILogger<GameBridge> logger)
{
    public const string HttpClientName = "GameBridge";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <param name="rejectionThrows">
    /// Set to have the plugin refusing the query, e.g. a path through a list item it doesn't find, throw
    /// <see cref="GameRejectedException"/> with its reason.
    /// </param>
    public async Task<BridgeRecordDto<TValues>> GetRecordAsync<TValues>(
        BridgeQuery query, CancellationToken cancellationToken, bool rejectionThrows = false) where TValues : new()
    {
        var record = await GetAsync<BridgeRecordDto<TValues>>(query.ToString(), cancellationToken, rejectionThrows);
        LogUnanswered([record]);
        return record;
    }

    /// <summary>
    /// As <see cref="GetRecordAsync{TValues}"/>, read once more when the game left values pending: a game busy with writes
    /// answers some reads too late.
    /// </summary>
    public async Task<BridgeRecordDto<TValues>> GetRecordAnsweredAsync<TValues>(
        BridgeQuery query, CancellationToken cancellationToken) where TValues : new()
    {
        var record = await GetRecordAsync<TValues>(query, cancellationToken);
        return record.Pending is { Count: > 0 } ? await GetRecordAsync<TValues>(query, cancellationToken) : record;
    }

    /// <param name="gapsExpected">
    /// Set when the game is expected to leave some values out (e.g. role ratings for players who can't play a position),
    /// so they aren't logged as problems.
    /// </param>
    public async Task<BridgeListDto<TValues>> GetListAsync<TValues>(
        BridgeQuery query, CancellationToken cancellationToken, bool gapsExpected = false) where TValues : new()
    {
        var list = await GetAsync<BridgeListDto<TValues>>(query.ToString(), cancellationToken);

        if (!gapsExpected)
        {
            LogUnanswered(list.Items);
        }

        return list;
    }

    /// <summary>
    /// As <see cref="GetListAsync{TValues}"/>, read once more when the game left any row's values pending: a busy game
    /// answers some reads before it has built their values (another team's squad came back with names only).
    /// </summary>
    public async Task<BridgeListDto<TValues>> GetListAnsweredAsync<TValues>(
        BridgeQuery query, CancellationToken cancellationToken, bool gapsExpected = false) where TValues : new()
    {
        var list = await GetListAsync<TValues>(query, cancellationToken, gapsExpected);

        return Unanswered(list).Count > 0 ? await GetListAsync<TValues>(query, cancellationToken, gapsExpected) : list;
    }

    /// <summary>The paths the game left pending in any of the list's rows, in the order first met.</summary>
    public static List<string> Unanswered<TValues>(BridgeListDto<TValues> list) where TValues : new()
    {
        return list.Items.SelectMany(row => row.Pending ?? []).Distinct().ToList();
    }

    /// <summary>The user's first-team players, one record each; "contexts" passes the user's manager and team.</summary>
    /// <param name="gapsExpected">As for <see cref="GetListAsync{TValues}"/>: e.g. a loan's clubs, for players not on one.</param>
    public async Task<BridgeListDto<TValues>> GetSquadAsync<TValues>(
        IEnumerable<string> paths, CancellationToken cancellationToken, bool gapsExpected = false) where TValues : new()
    {
        var squad = await GetAsync<BridgeListDto<TValues>>(
            $"/squad?contexts=true&props={Uri.EscapeDataString(string.Join(',', paths))}", cancellationToken);

        if (!gapsExpected)
        {
            LogUnanswered(squad.Items);
        }
        return squad;
    }

    /// <summary>The game's names for ids it uses as values, e.g. a team instruction's option ("MuchHigherTempo").</summary>
    public async Task<Dictionary<string, string?>> GetNamesAsync(IEnumerable<ulong> ids, CancellationToken cancellationToken)
    {
        var list = string.Join(',', ids.Distinct());

        return list.Length == 0
            ? []
            : await GetAsync<Dictionary<string, string?>>($"/names?ids={list}", cancellationToken);
    }

    /// <summary>Formats GBP amounts with the game's currency settings when the plugin supports it.</summary>
    public async Task<Dictionary<long, string>> FormatMoneyAsync(
        IEnumerable<long?> amounts, CancellationToken cancellationToken)
    {
        var values = string.Join(',', amounts.OfType<long>().Distinct().Select(
            amount => amount.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        if (values.Length == 0)
        {
            return [];
        }

        try
        {
            var displays = await GetAsync<Dictionary<long, string>>($"/money?amounts={values}", cancellationToken);
            // During startup the formatter can return an unresolved FM cash token.
            return displays.Where(pair => !string.IsNullOrWhiteSpace(pair.Value) &&
                !pair.Value.StartsWith("cash#", StringComparison.Ordinal)).ToDictionary();
        }
        catch (GameUnavailableException)
        {
            // Older plugins have no formatter. The numeric amounts and the game's existing labels still work.
            return [];
        }
    }

    /// <summary>A plugin endpoint whose JSON isn't a record, e.g. /enums or /instructions.</summary>
    public Task<T> GetJsonAsync<T>(string path, CancellationToken cancellationToken)
    {
        return GetAsync<T>(path, cancellationToken);
    }

    /// <summary>
    /// A write (see BridgeQuery.ToWrite). The game refusing it, e.g. a player already in the position, throws
    /// <see cref="GameRejectedException"/> with its reason.
    /// </summary>
    public Task<T> WriteAsync<T>(string path, CancellationToken cancellationToken)
    {
        return GetAsync<T>(path, cancellationToken, rejectionThrows: true, write: true);
    }

    // Writes go as POST with a header of the plugin's own: a web page can't send that header to localhost without a
    // CORS check the plugin never answers, so a page open in a browser can't change the game (plugin 0.13.0 refuses
    // writes sent any other way).
    private const string WriteHeader = "X-MCPFM-Write";

    private async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken, bool rejectionThrows = false, bool write = false)
    {
        var http = httpClientFactory.CreateClient(HttpClientName);
        HttpResponseMessage response;

        try
        {
            if (write)
            {
                // An empty body still states its length: HTTP.sys refuses a POST without one (411).
                using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new ByteArrayContent([]) };
                request.Headers.Add(WriteHeader, "true");
                response = await http.SendAsync(request, cancellationToken);
            }
            else
            {
                response = await http.GetAsync(path, cancellationToken);
            }
        }
        catch (HttpRequestException exception)
        {
            throw new GameUnavailableException(
                $"Football Manager isn't answering on {http.BaseAddress}: is the game running, with the MCPFM plugin installed?",
                exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new GameUnavailableException("The game didn't answer in time (it may be busy processing).", exception);
        }

        if (!response.IsSuccessStatusCode)
        {
            // The plugin answers errors in plain text, its first line being the reason (e.g. no save loaded yet).
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var reason = body.Split('\n')[0].Trim();

            if (rejectionThrows && response.StatusCode == HttpStatusCode.BadRequest)
            {
                throw new GameRejectedException(reason);
            }

            throw new GameUnavailableException($"The game couldn't answer ({(int)response.StatusCode}): {reason}");
        }

        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken)
            ?? throw new GameUnavailableException("The game sent an empty answer.");
    }

    private void LogUnanswered<TValues>(IReadOnlyCollection<BridgeRecordDto<TValues>> records) where TValues : new()
    {
        var pending = records.SelectMany(r => r.Pending ?? []).Distinct().ToList();
        var errors = records.SelectMany(r => r.Errors ?? []).Select(e => $"{e.Key}: {e.Value}").Distinct().ToList();

        if (pending.Count > 0)
        {
            logger.LogWarning("The game didn't answer {Paths} for some records", pending);
        }

        if (errors.Count > 0)
        {
            logger.LogWarning("The game rejected {Errors}", errors);
        }
    }
}
