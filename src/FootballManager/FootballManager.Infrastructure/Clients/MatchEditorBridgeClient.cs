using System.Globalization;
using System.Text.Json;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.Matches.Editing;
using FootballManager.Domain.Tactics.Editing;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos.Tactics.Editing;
using FootballManager.Infrastructure.Mappings;

namespace FootballManager.Infrastructure.Clients;

// Changes the user's match while it's being played, through the plugin, the way the match screen's own controls do:
// everything goes to the match's copy of the tactic (see LiveMatchConstants.Tactic), never to the slot.
internal sealed class MatchEditorBridgeClient(
    GameBridge bridge, GameVocabulary vocabulary, LiveMatchBridgeClient liveMatch, MatchTacticReader tacticReader,
    TeamInstructionReader teamInstructionReader) : IMatchEditorGameClient
{
    public async Task<EditableMatch?> GetMatchAsync(CancellationToken cancellationToken = default)
    {
        if (await liveMatch.MatchOnAsync(cancellationToken) is not { } on)
        {
            return null;
        }

        var keys = vocabulary.KeysAsync(cancellationToken);
        var settings = bridge.GetRecordAsync<BridgeTacticSettingsDto>(
            MatchTacticReader.OnTactic().Props([TacticConstants.MentalityValue, TacticConstants.MentalityOptions]), cancellationToken);
        var instructions = TeamInstructionsAsync(cancellationToken);
        var places = GetPlacesAsync(cancellationToken);

        await Task.WhenAll(keys, settings, instructions, places);

        var names = (await keys).Mentalities;
        var held = (await settings).Values;

        return new EditableMatch
        {
            Opponent = on.IsHome ? on.Fixture.AwayTeamName : on.Fixture.HomeTeamName,
            Clock = on.Fixture.Clock,
            Period = on.Fixture.Period,
            Mentality = OptionValues.Key(names, held.Mentality),
            Mentalities = OptionValues.Choices(held.MentalityOptions, names),
            TeamInstructions = await instructions,
            Places = await places
        };
    }

    // A busy game can leave a place unanswered; it's read once more. A substitute's minutes tell one who has come on and
    // gone off again from one still on the bench: the tactic holds both without a position.
    public async Task<List<MatchPlace>> GetPlacesAsync(CancellationToken cancellationToken = default)
    {
        var places = await tacticReader.PlacesAsync(cancellationToken)
            ?? await tacticReader.PlacesAsync(cancellationToken)
            ?? throw new GameUnavailableException("The game didn't give the whole lineup. Try again.");

        var played = (await liveMatch.NamedAsync(cancellationToken))
            .Where(player => player.CameOnMinute > 0 || player.CameOffMinute > 0)
            .Select(player => player.Id)
            .ToHashSet();

        foreach (var place in places)
        {
            place.HasPlayed = place.IsOnPitch || place.Index < TacticConstants.FirstBenchIndex || played.Contains(place.PlayerId);
        }

        return places;
    }

    public async Task<WriteOutcome> SetMentalityAsync(string mentality, CancellationToken cancellationToken = default)
    {
        var names = (await vocabulary.KeysAsync(cancellationToken)).Mentalities;
        var id = TacticKeys.IdOf(names, mentality) ?? throw new GameRejectedException($"The game has no mentality '{mentality}'.");

        var result = await bridge.WriteAsync<BridgeWriteResultDto>(
            MatchTacticReader.OnTactic().ToWrite(
                "/set", ("path", TacticConstants.MentalityDropdown), ("value", $"@{TacticConstants.MentalityOptions}[PropertyValue={id}]")),
            cancellationToken);

        return OptionValues.Outcome(result, names);
    }

    // The match screen has no way to choose an option: its quick changes step an instruction up or down. Each step says
    // where it landed, so the way there doesn't depend on the order the options are listed in: a step that leads away
    // from the option, or nowhere, turns round once.
    public async Task<WriteOutcome> SetTeamInstructionAsync(
        string instruction, string option, CancellationToken cancellationToken = default)
    {
        var entry = (await vocabulary.TeamInstructionsAsync(cancellationToken)).FirstOrDefault(i => i.Instruction == instruction)
            ?? throw new GameRejectedException($"The game has no team instruction '{instruction}'.");
        var target = entry.Options.FindIndex(o => o.Option == option);

        if (target < 0 || entry.TeamInstructionId is not { } id)
        {
            throw new GameRejectedException($"{instruction} has no option '{option}'.");
        }

        var held = (await bridge.GetRecordAsync<BridgeInstructionValueDto>(
            MatchTacticReader.OnTactic().Context(TacticConstants.TeamInstructionId, id).Props([TacticConstants.SelectedTeamInstruction]),
            cancellationToken)).Values.TeamInstruction;

        var before = TeamInstructionReader.OptionKey(entry, held);
        var at = IndexOf(entry, held);
        var up = at < 0 || target > at;
        var turned = false;

        for (var step = 0; at != target && step < entry.Options.Count + 1; step++)
        {
            held = await StepAsync(id, up, cancellationToken);
            var landed = IndexOf(entry, held);

            if (landed == at || (at >= 0 && landed >= 0 && Math.Abs(target - landed) > Math.Abs(target - at)))
            {
                // Neither way leads there: back to where it was before this step.
                if (turned)
                {
                    held = landed == at ? held : await StepAsync(id, !up, cancellationToken);
                    break;
                }

                turned = true;
                up = !up;
            }

            at = landed;
        }

        // Held under a name the list doesn't have, it isn't the option asked for.
        return new WriteOutcome(before, TeamInstructionReader.OptionKey(entry, held) ?? "an unlisted option");
    }

    private async Task<ulong?> StepAsync(int instructionId, bool up, CancellationToken cancellationToken)
    {
        var result = await bridge.WriteAsync<BridgeWriteResultDto>(
            BridgeQuery.Write("/match-instruction", [("id", Format(instructionId)), ("steps", up ? "1" : "-1")]), cancellationToken);

        return OptionValues.ValueOf(result.After);
    }

    public async Task SubstituteAsync(IReadOnlyCollection<(int Off, int On)> places, CancellationToken cancellationToken = default)
    {
        await bridge.WriteAsync<JsonElement>(
            BridgeQuery.Write("/substitute",
            [
                ("off", string.Join(',', places.Select(place => Format(place.Off)))),
                ("on", string.Join(',', places.Select(place => Format(place.On))))
            ]),
            cancellationToken);
    }

    // The game only has its list of instructions once its tactics screen has been opened: without it, the rest of the
    // match can still be changed. The ids past the tactic's own aren't instructions it holds but the tactics screen's
    // combinations of others (underlaps with overlaps), which the match's quick changes can't step: those others can be.
    private async Task<List<TeamInstructionOptions>> TeamInstructionsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var instructions = teamInstructionReader.ReadAsync(MatchTacticReader.OnTactic, cancellationToken);
            var held = (await vocabulary.TeamInstructionsAsync(cancellationToken))
                .Where(entry => entry.TeamInstructionId < TacticConstants.TeamInstructionIdCount)
                .Select(entry => entry.Instruction)
                .ToHashSet();

            return (await instructions).Where(instruction => held.Contains(instruction.Key)).ToList();
        }
        catch (GameUnavailableException) when (!cancellationToken.IsCancellationRequested)
        {
            return [];
        }
    }

    private static int IndexOf(BridgeTeamInstructionDto entry, ulong? id)
    {
        return id is null ? -1 : entry.Options.FindIndex(option => option.Id == id);
    }

    private static string Format(int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }
}
