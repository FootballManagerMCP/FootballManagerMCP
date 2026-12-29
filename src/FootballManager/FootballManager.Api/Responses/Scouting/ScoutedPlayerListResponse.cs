using FootballManager.Domain.Scouting;

namespace FootballManager.Api.Responses.Scouting;

public class ScoutedPlayerListResponse
{
    public ScoutingSource Source { get; set; }

    /// <summary>The game's display name for the shortlist that was read.</summary>
    public string? Shortlist { get; set; }

    /// <summary>The count from the shortlist dropdown, which can exceed the size of the game's player table.</summary>
    public int? ShortlistSize { get; set; }

    public RecruitmentFocusResponse? Focus { get; set; }
    public FocusPool? Pool { get; set; }

    /// <summary>The search screen's state, for the player search.</summary>
    public PlayerSearchStatusResponse? Search { get; set; }

    /// <summary>The players listed here.</summary>
    public int Count { get; set; }

    /// <summary>The size of the game's player table before any limit.</summary>
    public int Total { get; set; }

    public bool? HiddenDataMasked { get; set; }
    public List<ScoutedPlayerResponse> Players { get; set; } = [];
}
