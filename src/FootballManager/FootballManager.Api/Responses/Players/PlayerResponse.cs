namespace FootballManager.Api.Responses.Players;

public class PlayerResponse
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int? Age { get; set; }
    public string? Positions { get; set; }
    public string? BestRole { get; set; }
    public string? Personality { get; set; }
    public string? Morale { get; set; }
    public int? Condition { get; set; }
    public int? MatchSharpness { get; set; }
    public bool IsInjured { get; set; }
    public double? AverageRating { get; set; }

    /// <summary>Current playing club when different from the user's club (e.g. loaned out).</summary>
    public string? Club { get; set; }

    /// <summary>Only sent when true.</summary>
    public bool? IsLoanedOut { get; set; }
    public bool? IsOnLoanIn { get; set; }

    /// <summary>The statuses the game shows for them; null when there are none.</summary>
    public List<PlayerStatusResponse>? Statuses { get; set; }

    /// <summary>Squad registration status per competition; null when empty.</summary>
    public List<PlayerRegistrationResponse>? Registrations { get; set; }

    /// <summary>Active suspensions; null when there are none.</summary>
    public List<PlayerSuspensionResponse>? Suspensions { get; set; }

    /// <summary>Accumulated yellow/red cards and proximity to a ban per scope; null when zero cards.</summary>
    public List<PlayerCardStatusResponse>? Discipline { get; set; }

    /// <summary>Only for a player on trial at the club: the day his trial ends.</summary>
    public string? TrialUntil { get; set; }

    /// <summary>Category ("technical", "mental", ...) to attribute name to value: "12", "11-14" or null if masked.</summary>
    public Dictionary<string, Dictionary<string, string?>>? Attributes { get; set; }

    /// <summary>This season, all competitive matches for the club together.</summary>
    public PlayerSeasonStatsResponse? SeasonStats { get; set; }

    /// <summary>Only when asked for, with the squad status, loan and promises.</summary>
    public PlayerContractResponse? Contract { get; set; }

    public SquadStatusResponse? SquadStatus { get; set; }

    /// <summary>Only while he's on loan, at the club or away from it.</summary>
    public PlayerLoanResponse? Loan { get; set; }

    /// <summary>The promises still to keep; left out when there are none.</summary>
    public List<PlayerPromiseResponse>? Promises { get; set; }

    public int? CurrentAbility { get; set; }
    public int? PotentialAbility { get; set; }
}
