using FootballManager.Domain.Messages;

namespace FootballManager.Domain.Continuing;

/// <summary>One step of the game's Continue button: where it was, where it stands now, and the messages it opened.</summary>
public class ContinuedGame
{
    /// <summary>The button was pressed. False for a dry run, and when something else has to be done first.</summary>
    public bool Applied { get; set; }

    /// <summary>The save open in the game.</summary>
    public string? Save { get; set; }

    /// <summary>The in-game date before, "2026-07-13".</summary>
    public string? From { get; set; }

    /// <summary>The in-game date now.</summary>
    public string? Date { get; set; }

    /// <summary>What the button stands at now.</summary>
    public ContinueStep Next { get; set; }

    /// <summary>The game's own key for it, which names the screen when it leads to one.</summary>
    public string? State { get; set; }

    /// <summary>The messages this step opened, which marks them as read.</summary>
    public List<InboxMessage> Messages { get; set; } = [];

    /// <summary>The messages waiting for an answer, when that's what holds the game.</summary>
    public List<InboxMessage> MustAnswer { get; set; } = [];

    public int? Unread { get; set; }
}
