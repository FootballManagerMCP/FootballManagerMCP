namespace FootballManager.Domain.SetPieces;

/// <summary>A job a player can be given, in the game's words.</summary>
/// <param name="IsTaken">As many players as the game allows hold it already.</param>
public sealed record SetPieceJobOption(string Job, bool IsTaken);
