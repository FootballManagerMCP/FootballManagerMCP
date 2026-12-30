namespace FootballManager.Domain.Tactics.Editing;

/// <summary>Whom a player can be told to mark, out of possession.</summary>
/// <param name="Value">The game's value for it.</param>
/// <param name="Name">
/// A position's code (e.g. "AMC"), or an opponent as the game lists him, with his position: "Jack Hinshelwood (AM (C))".
/// </param>
public sealed record MarkingTarget(long Value, string Name);
