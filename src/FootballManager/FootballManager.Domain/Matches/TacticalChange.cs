namespace FootballManager.Domain.Matches;

/// <summary>A change to the tactic of the user's match, seen while the match was being played.</summary>
public class TacticalChange
{
    /// <summary>The match clock when the change was seen, e.g. "63:12": it was made since the look before.</summary>
    public string? Clock { get; set; }

    /// <summary>The game's key for the part of the match, e.g. "SecondHalf", "HalfTime".</summary>
    public string? Period { get; set; }

    public TacticalSetting Setting { get; set; }

    /// <summary>The team instruction's key, for a <see cref="TacticalSetting.TeamInstruction"/> change (e.g. "Tempo").</summary>
    public string? Instruction { get; set; }

    /// <summary>The player, for a change to a player's position or role.</summary>
    public int? PlayerId { get; set; }

    public string? Player { get; set; }

    /// <summary>
    /// A key (mentality, formation, instruction option, role) or a position code ("DCL"): for a player coming on, the
    /// position he took (To); for one going off, the one he left (From).
    /// </summary>
    public string? From { get; set; }

    public string? To { get; set; }
}
