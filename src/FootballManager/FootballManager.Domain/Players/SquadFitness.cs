namespace FootballManager.Domain.Players;

/// <summary>The user's first team as the Medical Centre sees it.</summary>
public class SquadFitness
{
    public string TeamName { get; set; } = string.Empty;
    public List<PlayerFitness> Players { get; set; } = [];
}

public class PlayerFitness
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }

    /// <summary>Condition in percent, and the game's word for it (e.g. "Peak").</summary>
    public int? Condition { get; set; }

    public string? ConditionLabel { get; set; }

    /// <summary>Match sharpness in percent, and the game's word for it (e.g. "Sharp").</summary>
    public int? Sharpness { get; set; }

    public string? SharpnessLabel { get; set; }

    /// <summary>The game's fatigue number: the higher, the more tired.</summary>
    public int? Fatigue { get; set; }

    /// <summary>Recent matches and minutes, e.g. "3 matches (237/270 minutes) in last 14 days".</summary>
    public string? MatchLoad { get; set; }

    /// <summary>The Medical Centre's overall injury risk number: the higher, the riskier.</summary>
    public int? InjuryRisk { get; set; }

    /// <summary>The main factor behind the risk, e.g. "Match fatigue", "Recent injury".</summary>
    public string? InjuryRiskReason { get; set; }

    /// <summary>The Medical Centre's one-line assessment.</summary>
    public string? InjuryRiskNote { get; set; }

    /// <summary>The current injury; null when the player is fit.</summary>
    public PlayerInjury? Injury { get; set; }
}

public class PlayerInjury
{
    /// <summary>E.g. "A tight groin".</summary>
    public string? Description { get; set; }

    /// <summary>How it happened, e.g. "Injured turning sharply".</summary>
    public string? Cause { get; set; }

    /// <summary>Where it happened, e.g. "Received in a training incident".</summary>
    public string? ReceivedIn { get; set; }

    public string? Date { get; set; }

    /// <summary>Days until the expected return, and the game's text, e.g. "Expected to return in 1 day".</summary>
    public int? ReturnDays { get; set; }

    public string? Return { get; set; }

    /// <summary>The Medical Centre's advice on minutes for the next match.</summary>
    public string? NextMatchAdvice { get; set; }

    public bool? IsRecurring { get; set; }
}
