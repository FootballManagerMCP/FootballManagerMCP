using FootballManager.Domain.Matches;

namespace FootballManager.Api.Responses.Matches;

public class LiveMatchResponse
{
    public string? Date { get; set; }
    public string? Competition { get; set; }
    public Venue Venue { get; set; }
    public required string Opponent { get; set; }

    /// <summary>The game's key, e.g. "FirstHalf", "SecondHalf".</summary>
    public string? Period { get; set; }

    /// <summary>"49:25".</summary>
    public string? Clock { get; set; }

    public int? GoalsFor { get; set; }
    public int? GoalsAgainst { get; set; }
    public TeamMatchStatsResponse? TeamStats { get; set; }
    public TeamMatchStatsResponse? OpponentStats { get; set; }
    public List<MatchGoalResponse> Goals { get; set; } = [];
    public PenaltyShootoutResponse? PenaltyShootout { get; set; }

    /// <summary>Only sent when someone has been booked.</summary>
    public List<MatchBookingResponse>? Bookings { get; set; }

    public List<LiveMatchPlayerResponse> Players { get; set; } = [];

    /// <summary>The user's substitutes who haven't come on.</summary>
    public List<LiveMatchSubstituteResponse> Bench { get; set; } = [];

    public string? Momentum { get; set; }

    /// <summary>The staff's latest touchline feedback (the match screen keeps only the last few); only sent when there's some.</summary>
    public List<MatchFeedbackResponse>? Feedback { get; set; }

    /// <summary>The tactic the match is being played with, as it stands.</summary>
    public MatchTacticResponse? Tactic { get; set; }

    /// <summary>The changes made to it, seen since tacticWatchedFrom; empty when none were made.</summary>
    public List<TacticalChangeResponse>? TacticalChanges { get; set; }

    /// <summary>The match clock when watching began.</summary>
    public string? TacticWatchedFrom { get; set; }

    /// <summary>The match split at the user's changes, the last spell ongoing.</summary>
    public List<MatchSpellResponse>? Spells { get; set; }
}
