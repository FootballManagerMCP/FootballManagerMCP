namespace FootballManager.Infrastructure.Clients;

/// <summary>A player of the club the user can pick, and where the game holds them.</summary>
/// <param name="TeamPath">Their team, from the manager: the user's own, or another of the club's.</param>
/// <param name="ListIndex">Their place among that team's players.</param>
/// <param name="DatabaseIndex">Their place in the game's database, which is how the matchday squad names its players.</param>
/// <param name="ClubId">The club they play for now, another one than the user's while on loan there.</param>
internal sealed record PickablePlayer(string TeamPath, int ListIndex, int? DatabaseIndex, int Id, string Name, int? ClubId);
