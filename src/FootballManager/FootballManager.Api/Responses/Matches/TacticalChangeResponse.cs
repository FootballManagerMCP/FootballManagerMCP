using FootballManager.Domain.Matches;

namespace FootballManager.Api.Responses.Matches;

public class TacticalChangeResponse
{
    /// <summary>The match clock when the change was seen, e.g. "63:12": it was made since the look before, seconds earlier.</summary>
    public string? Clock { get; set; }

    /// <summary>The game's key, e.g. "SecondHalf", "HalfTime".</summary>
    public string? Period { get; set; }

    public TacticalSetting Setting { get; set; }

    /// <summary>The team instruction's key, for a TeamInstruction change.</summary>
    public string? Instruction { get; set; }

    /// <summary>For a change to a player's position or role.</summary>
    public int? PlayerId { get; set; }

    public string? Player { get; set; }

    /// <summary>A key (mentality, formation, instruction option, role) or a position code ("DCL").</summary>
    public string? From { get; set; }

    public string? To { get; set; }
}
