using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.Tactics.Editing;
using FootballManager.Domain.Tactics.Opposition;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos;
using FootballManager.Infrastructure.Dtos.Tactics;
using FootballManager.Infrastructure.Dtos.Tactics.Editing;
using FootballManager.Infrastructure.Mappings;
using Mapster;

namespace FootballManager.Infrastructure.Clients;

// The opposition instructions screen, through its own tables and dropdowns.
internal sealed class OppositionInstructionsBridgeClient(GameBridge bridge) : IOppositionInstructionsGameClient
{
    private static readonly string[] InstructionPaths =
    [
        OppositionConstants.Marking, OppositionConstants.Pressing, OppositionConstants.Tackling, OppositionConstants.ShowOntoFoot
    ];

    public IReadOnlyDictionary<OppositionInstruction, List<string>> Options { get; } =
        Enum.GetValues<OppositionInstruction>().ToDictionary(instruction => instruction, instruction => Control(instruction).Names.Values.ToList());

    public async Task<OppositionInstructions> GetAsync(CancellationToken cancellationToken = default)
    {
        var players = await RowsAsync(
            OppositionConstants.Players,
            [OppositionConstants.PlayerId, OppositionConstants.PlayerName, OppositionConstants.Index, OppositionConstants.UsesOwnInstructions],
            cancellationToken);
        var positions = await RowsAsync(OppositionConstants.Positions, [], cancellationToken);

        return new OppositionInstructions
        {
            Players = players.Adapt<List<OppositionPlayer>>(),
            Positions = positions.Adapt<List<OppositionPosition>>()
        };
    }

    public async Task<WriteOutcome> SetAsync(
        OppositionPlayer player, OppositionInstruction instruction, string option, CancellationToken cancellationToken = default)
    {
        var (path, names) = Control(instruction);
        var value = TacticKeys.IdOf(names, option) ?? throw new GameRejectedException($"{instruction} has no option '{option}'.");
        var position = player.Position ?? throw new GameRejectedException($"The game doesn't give {player.Name}'s position.");

        // The table's rows carry the tactic without its flag, and the dropdown's options wrap what it sends in RowData.
        var target = BridgeQuery.FromHuman()
            .Base(TacticConstants.Tactic)
            .Context(TacticConstants.TacticFlag, false)
            .Context(TacticConstants.TeamSelectionIndex, player.Index)
            .Context(OppositionConstants.PositionMask, (uint)PositionMasks.Of(position))
            .Context(OppositionConstants.SelectedRows, OppositionConstants.NoSelectedRows);

        var result = await bridge.WriteAsync<BridgeWriteResultDto>(
            target.ToWrite("/set", ("path", path), ("value", $"@{path}{OppositionConstants.OptionsSuffix}[PropertyValue={value}].RowData")),
            cancellationToken);

        return OptionValues.Outcome(result, names);
    }

    private async Task<List<BridgeOppositionRowDto>> RowsAsync(string list, string[] paths, CancellationToken cancellationToken)
    {
        var rows = await bridge.GetListAsync<BridgeOppositionRowDto>(
            BridgeQuery.FromHuman()
                .List(list)
                .Context(TacticConstants.TacticFlag, true)
                .WithHumanAndTeam()
                .Props([OppositionConstants.Position, .. paths, .. InstructionPaths]),
            cancellationToken);

        // An instruction that didn't come isn't "none": the user would be told nothing is set.
        return rows.Items.All(row => row.Pending is null or [])
            ? rows.Items.Select(row => row.Values).ToList()
            : throw new GameUnavailableException("The game didn't answer every opposition instruction. Try again.");
    }

    private static (string Path, IReadOnlyDictionary<long, string> Names) Control(OppositionInstruction instruction)
    {
        return instruction switch
        {
            OppositionInstruction.TightMarking => (OppositionConstants.Marking, OppositionConstants.OnOff),
            OppositionInstruction.TriggerPress => (OppositionConstants.Pressing, OppositionConstants.OnOff),
            OppositionInstruction.Tackling => (OppositionConstants.Tackling, OppositionConstants.Tackles),
            _ => (OppositionConstants.ShowOntoFoot, OppositionConstants.Feet)
        };
    }
}
