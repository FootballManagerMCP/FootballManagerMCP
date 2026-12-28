using FM.GamePlugin;
using FootballManager.Plugin.Data;
using SI.Core;

namespace FootballManager.Plugin.Writes;

// The tactic the user's match is being played with: the match screen's "Match" root binding holds it as Tactic (a
// MatchTactic record). The game puts that root up while the user's match is on and takes it down once they leave the
// match screen; it copies the active slot into the tactic at kick-off, and the changes made during the match go there,
// never to the slot. It's read with the user's manager and team as contexts, as the live match reader does.
internal static class MatchTactic
{
    public const string Root = "Match";
    public const string BasePath = "Tactic";

    // Selection indexes on the match tactic: 0-10 the starting eleven, 11 to 22 the substitutes.
    public const int FirstSubstituteIndex = 11;
    public const int LastSelectionIndex = 22;

    public static DataQuery Query()
    {
        return new DataQuery(Root, [], BasePath: BasePath, WithHumanAndTeam: true);
    }

    /// <summary>Whether the match screen holds a match.</summary>
    public static Task<bool> IsOnScreenAsync()
    {
        return MainThreadDispatcher.RunAsync(() => GameBindings.FindChild(GameBindings.Get().m_root, Root) is not null);
    }

    /// <summary>Refuses unless the match screen holds a match.</summary>
    public static async Task EnsureOnScreenAsync()
    {
        if (!await IsOnScreenAsync())
        {
            throw new ArgumentException("No match is on screen: the game only holds the match tactic while the user's match is being played.");
        }
    }

    // The match tactic, copied so it stays valid across frames, with the contexts to read it with.
    public static async Task<(TypedValue Tactic, List<RequestContext> Contexts)> ResolveAsync(TimeSpan timeout)
    {
        await EnsureOnScreenAsync();
        return await DataQueries.ResolveSourceAsync(Query(), timeout);
    }

    // Main thread: sends one native event on the match tactic, as its screens do.
    public static void Send(InteropEventIDs id, TypedValue tactic, TypedValue? data)
    {
        var target = TypedValueReader.AsReference(tactic) ?? throw new InvalidOperationException("The match tactic isn't a game record.");
        Subsystems.Get<GameInteropSubsystem>().SendEvent((uint)id, target, data);
    }
}
