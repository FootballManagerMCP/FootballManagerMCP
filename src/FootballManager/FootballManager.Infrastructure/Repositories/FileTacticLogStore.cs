using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.Matches;
using FootballManager.Infrastructure.Settings;
using Microsoft.Extensions.Logging;

namespace FootballManager.Infrastructure.Repositories;

// The tactic logs of the matches watched being played, one JSON file per match in the configured folder, named by the
// user's team and the match date.
internal sealed class FileTacticLogStore(InfrastructureSettings settings, ILogger<FileTacticLogStore> logger) : ITacticLogStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task SaveAsync(MatchTacticLog log, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(settings.TacticLogFolder);

        // Written aside then moved over the last one, so a log is never left half written.
        var path = PathOf(log.TeamId, log.Date);
        var written = path + ".tmp";

        await File.WriteAllTextAsync(written, JsonSerializer.Serialize(log, JsonOptions), cancellationToken);
        File.Move(written, path, overwrite: true);
    }

    public async Task<MatchTacticLog?> FindAsync(int teamId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var path = PathOf(teamId, date);

        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<MatchTacticLog>(await File.ReadAllTextAsync(path, cancellationToken), JsonOptions);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "The tactic log {Path} can't be read", path);
            return null;
        }
    }

    private string PathOf(int teamId, DateOnly date)
    {
        var name = string.Create(CultureInfo.InvariantCulture, $"{teamId}-{date:yyyy-MM-dd}.json");
        return Path.Combine(settings.TacticLogFolder, name);
    }
}
