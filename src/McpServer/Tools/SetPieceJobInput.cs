namespace McpServer.Tools;

/// <summary>A job to give a player, in the game's words.</summary>
public sealed record SetPieceJobInput(int PlayerId, string Job);
