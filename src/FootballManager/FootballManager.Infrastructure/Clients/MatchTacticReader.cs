using FootballManager.Application.Exceptions;
using FootballManager.Domain.Matches;
using FootballManager.Domain.Matches.Editing;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos;
using FootballManager.Infrastructure.Dtos.Tactics;
using FootballManager.Infrastructure.Mappings;

namespace FootballManager.Infrastructure.Clients;

// Reads the tactic the user's match is being played with (see LiveMatchConstants.Tactic), named by keys as the active
// tactic is: the mentality, the formations, the team instructions, and who plays where in which role.
internal sealed class MatchTacticReader(GameBridge bridge, GameVocabulary vocabulary, TeamInstructionReader teamInstructionReader)
{
    public async Task<MatchTactic> ReadAsync(CancellationToken cancellationToken)
    {
        var keys = vocabulary.KeysAsync(cancellationToken);
        var settings = bridge.GetRecordAsync<BridgeTacticOverviewDto>(
            OnTactic().Props([TacticConstants.MentalityValue, .. TacticConstants.TeamInstructions]), cancellationToken);
        var inPossession = FormationAsync(inPossession: true, cancellationToken);
        var outOfPossession = FormationAsync(inPossession: false, cancellationToken);
        var lineupInPossession = LineupAsync(inPossession: true, cancellationToken);
        var lineupOutOfPossession = LineupAsync(inPossession: false, cancellationToken);
        var instructions = TeamInstructionsAsync(settings, cancellationToken);

        await Task.WhenAll(keys, settings, inPossession, outOfPossession, lineupInPossession, lineupOutOfPossession, instructions);

        var names = await keys;

        return new MatchTactic
        {
            Mentality = Key(names.Mentalities, (await settings).Values.MentalityId),
            InPossessionFormation = Key(names.Formations, (await inPossession).Values.Id),
            OutOfPossessionFormation = Key(names.Formations, (await outOfPossession).Values.Id),
            TeamInstructions = await instructions,
            Players = Players((await lineupInPossession).Items, (await lineupOutOfPossession).Items, names)
        };
    }

    /// <summary>
    /// The matchday squad's places in the match, starters then substitutes, and who is on the pitch; null when the game
    /// left some unanswered.
    /// </summary>
    public async Task<List<MatchPlace>?> PlacesAsync(CancellationToken cancellationToken)
    {
        var places = (await LineupAsync(inPossession: true, cancellationToken)).Items;

        if (LineupUnanswered(places))
        {
            return null;
        }

        return places
            .Select((place, index) => (Index: index, place.Values))
            .Where(place => place.Values.PlayerId is > 0)
            .Select(place => new MatchPlace
            {
                Index = place.Index,
                PlayerId = place.Values.PlayerId!.Value,
                Name = place.Values.PlayerName,
                IsOnPitch = place.Values.Position is not (null or 0),
                Position = Position(place.Values.Position)
            })
            .ToList();
    }

    /// <summary>A query on the match's tactic, read and written with the user's manager and team, as the match screen does.</summary>
    public static BridgeQuery OnTactic()
    {
        return BridgeQuery.FromLiveMatch().Base(LiveMatchConstants.Tactic).WithHumanAndTeam();
    }

    private Task<BridgeRecordDto<BridgeFormationDto>> FormationAsync(bool inPossession, CancellationToken cancellationToken)
    {
        return bridge.GetRecordAsync<BridgeFormationDto>(
            OnTactic().Context(TacticConstants.InPossession, inPossession).Props([TacticConstants.FormationName, TacticConstants.Formation]),
            cancellationToken);
    }

    // By the tactics screen's catalog when the game has it, else the main ones by the game's property names. A look
    // that names them otherwise than the one before changes nothing: only an instruction known in both is compared.
    private async Task<Dictionary<string, string?>> TeamInstructionsAsync(
        Task<BridgeRecordDto<BridgeTacticOverviewDto>> settings, CancellationToken cancellationToken)
    {
        try
        {
            var instructions = await teamInstructionReader.ReadAsync(OnTactic, cancellationToken);

            if (instructions.Any(instruction => instruction.Current is not null))
            {
                return instructions.ToDictionary(instruction => instruction.Key, instruction => instruction.Current);
            }
        }
        catch (GameUnavailableException) when (!cancellationToken.IsCancellationRequested)
        {
        }

        return await teamInstructionReader.ReadPlainAsync((await settings).Values, cancellationToken);
    }

    private Task<BridgeListDto<BridgeLineupSlotDto>> LineupAsync(bool inPossession, CancellationToken cancellationToken)
    {
        return bridge.GetListAsync<BridgeLineupSlotDto>(
            OnTactic()
                .Context(TacticConstants.InPossession, inPossession)
                .Each(TacticConstants.TeamSelectionIndex, 0, LiveMatchConstants.LastSelectionIndex)
                .Props([
                    TacticConstants.LineupPlayerId, TacticConstants.LineupPlayerName, TacticConstants.PositionValue,
                    TacticConstants.PositionRole
                ]),
            cancellationToken,
            gapsExpected: true);
    }

    // The players on the pitch: those in a place with a position. One who has gone off keeps his place with none (0), and
    // a place left empty answers no position and leaves its player unanswered. Both phases answer in selection index
    // order.
    private static List<MatchTacticPlayer>? Players(
        List<BridgeRecordDto<BridgeLineupSlotDto>> inPossession, List<BridgeRecordDto<BridgeLineupSlotDto>> outOfPossession,
        TacticKeys names)
    {
        if (LineupUnanswered(inPossession))
        {
            return null;
        }

        return inPossession
            .Select((place, index) => (With: place.Values, Without: outOfPossession.ElementAtOrDefault(index)?.Values ?? new BridgeLineupSlotDto()))
            .Where(place => place.With.PlayerId is > 0 && place.With.Position is not 0)
            .Select(place => new MatchTacticPlayer
            {
                PlayerId = place.With.PlayerId!.Value,
                Name = place.With.PlayerName,
                Position = Position(place.With.Position),
                Role = Role(names.Roles(inPossession: true), place.With.PositionRole),
                OutOfPossessionPosition = Position(place.Without.Position),
                OutOfPossessionRole = Role(names.Roles(inPossession: false), place.Without.PositionRole)
            })
            .ToList();
    }

    // A place with no position answered, or with a position and no player, would pass for a player gone off: the lineup is
    // then unknown for this look.
    private static bool LineupUnanswered(IEnumerable<BridgeRecordDto<BridgeLineupSlotDto>> places)
    {
        return places.Any(place => Unanswered(place, TacticConstants.PositionValue)
            || (Unanswered(place, TacticConstants.LineupPlayerId) && place.Values.Position is not 0));
    }

    private static bool Unanswered(BridgeRecordDto<BridgeLineupSlotDto> place, string path)
    {
        return place.Pending?.Contains(path) == true;
    }

    private static string? Position(ulong? mask)
    {
        return mask is { } value and not 0 ? PositionMasks.ToPosition(value)?.Code : null;
    }

    private static string? Role(IReadOnlyDictionary<ulong, string> keys, ulong? mask)
    {
        return mask is { } value and not 0 ? keys.GetValueOrDefault(value) : null;
    }

    private static string? Key(IReadOnlyDictionary<long, string> keys, long? id)
    {
        return id is { } value ? keys.GetValueOrDefault(value) : null;
    }
}
