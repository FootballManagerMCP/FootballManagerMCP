using FootballManager.Domain.Matches.Playing;

namespace FootballManager.Api.Responses.Matches;

public class PlayedMatchResponse
{
    /// <summary>The match was taken further. False for a dry run.</summary>
    public bool Applied { get; set; }

    /// <summary>The save open in the game.</summary>
    public string? Save { get; set; }

    /// <summary>
    /// Why the match was stopped at: Minute (the check asked for, or the regular one), ScoreChanged, RedCard, PlayerInjured, Interrupted
    /// (by the game or the user), Break, FullTime, LeftMatch, TimeLimit or GameScreen. Not sent for a dry run.
    /// </summary>
    public MatchStop? StoppedBy { get; set; }

    /// <summary>Where the match stands: TeamSelection, Loading, Break, Playing, Paused, FullTime, GameScreen or None.</summary>
    public MatchStage Stage { get; set; }

    /// <summary>The game's own key for what its Continue button stands at.</summary>
    public string? State { get; set; }

    public string? Opponent { get; set; }

    /// <summary>"49:25".</summary>
    public string? Clock { get; set; }

    /// <summary>The game's key, e.g. "FirstHalf", "HalfTime".</summary>
    public string? Period { get; set; }

    public int? GoalsFor { get; set; }
    public int? GoalsAgainst { get; set; }

    /// <summary>The match in full, as it stands; only sent while the match screen is up.</summary>
    public LiveMatchResponse? Match { get; set; }
}
