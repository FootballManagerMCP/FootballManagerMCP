namespace FootballManager.Domain.Tactics.Editing;

/// <summary>A lineup slot's marking target, out of possession, and those the game offers for the instruction it holds.</summary>
/// <param name="Instruction">
/// The marking target instruction the slot holds: <see cref="MarkingInstructions.Position"/>,
/// <see cref="MarkingInstructions.Player"/>, or none.
/// </param>
/// <param name="Held">Null when no target is chosen: the player then has nobody to mark.</param>
/// <param name="Options">Positions, or the next opponent's players. Empty when the slot holds no such instruction.</param>
public sealed record MarkingTargets(string? Instruction, MarkingTarget? Held, List<MarkingTarget> Options);
