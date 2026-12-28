using FootballManager.Api.Responses.Messages;
using FootballManager.Domain.Continuing;

namespace FootballManager.Api.Responses.Continuing;

public class ContinuedGameResponse
{
    /// <summary>The button was pressed. False for a dry run, and when something else has to be done first (next says what).</summary>
    public bool Applied { get; set; }

    /// <summary>The save open in the game.</summary>
    public string? Save { get; set; }

    /// <summary>The in-game date before. Only sent when it changed.</summary>
    public string? From { get; set; }

    /// <summary>The in-game date now.</summary>
    public string? Date { get; set; }

    /// <summary>
    /// What comes next. Advance: the game moves on in time. OpenMessages: unread messages come first. AnswerMessage: one
    /// waits for an answer (mustAnswer). Wait: the game is still busy. GameScreen: one of the game's screens, named by state.
    /// </summary>
    public ContinueStep Next { get; set; }

    /// <summary>The game's own key for the button's state.</summary>
    public string? State { get; set; }

    /// <summary>The messages this step opened, which marks them as read, newest first.</summary>
    public List<InboxMessageResponse>? Messages { get; set; }

    /// <summary>The messages flagged as waiting for an answer, when that's what holds the game.</summary>
    public List<InboxMessageResponse>? MustAnswer { get; set; }

    public int? Unread { get; set; }
}
