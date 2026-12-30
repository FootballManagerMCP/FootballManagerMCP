using FootballManager.Domain.Tactics.Editing;
using FootballManager.Domain.Tactics.Opposition;

namespace FootballManager.Application.Interfaces;

public interface IOppositionInstructionsGameClient
{
    /// <summary>The options of each instruction, by key; "None" clears it.</summary>
    IReadOnlyDictionary<OppositionInstruction, List<string>> Options { get; }

    /// <summary>The instructions for the next opponent. Without a next match there are no players.</summary>
    Task<OppositionInstructions> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Sets one instruction of one opponent, who must have instructions of his own.</summary>
    Task<WriteOutcome> SetAsync(
        OppositionPlayer player, OppositionInstruction instruction, string option, CancellationToken cancellationToken = default);
}
