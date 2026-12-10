namespace FootballManager.Domain.Matches;

/// <summary>What a change made during a match was about.</summary>
public enum TacticalSetting
{
    Mentality,
    InPossessionFormation,
    OutOfPossessionFormation,
    TeamInstruction,
    InPossessionPosition,
    InPossessionRole,
    OutOfPossessionPosition,
    OutOfPossessionRole,

    /// <summary>A player came on: a substitute, in the position of the one he replaced.</summary>
    PlayerOn,

    /// <summary>A player left the pitch: substituted, sent off or injured.</summary>
    PlayerOff
}
