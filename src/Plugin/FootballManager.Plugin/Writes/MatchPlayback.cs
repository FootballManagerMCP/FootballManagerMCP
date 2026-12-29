using System.Diagnostics;
using FM.Match;
using FootballManager.Plugin.Data;
using SI.Core;

namespace FootballManager.Plugin.Writes;

// Plays or pauses the user's match, as the match screen's play button does: it raises MatchTogglePlayPauseEvent (no
// fields), which turns one into the other, and shows which it is by the match's IsPlaying. The event goes only when the
// match isn't as asked, so asking twice never undoes the first.
internal static class MatchPlayback
{
    private const string IsPlayingPath = "IsPlaying";

    // How long the match is given to stop or go on.
    private static readonly TimeSpan ReactionTime = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan PollDelay = TimeSpan.FromMilliseconds(100);

    /// <summary>Makes the match play or pause. Only describes it unless told to send.</summary>
    public static async Task<string> SetAsync(bool playing, bool send, TimeSpan timeout)
    {
        await MatchTactic.EnsureOnScreenAsync();

        var before = await IsPlayingAsync(timeout)
            ?? throw new ArgumentException("The game didn't say whether the match is playing, so nothing was pressed. Try again.");
        var sent = send && before != playing;
        bool? after = before;

        if (sent)
        {
            await MainThreadDispatcher.RunAsync(() =>
            {
                Subsystems.Get<EventSubsystem>().SendEvent(new MatchTogglePlayPauseEvent());
                return true;
            });

            after = await BecomesAsync(playing, timeout);
        }

        return Json.Serialize(new Dictionary<string, object?>
        {
            ["playingBefore"] = before,
            ["sent"] = sent,
            ["playing"] = after
        });
    }

    // The last answer, once the match is as asked or the time to react is up.
    private static async Task<bool?> BecomesAsync(bool playing, TimeSpan timeout)
    {
        var waited = Stopwatch.StartNew();
        bool? now;

        do
        {
            await Task.Delay(PollDelay);
            now = await IsPlayingAsync(timeout);
        }
        while (now != playing && waited.Elapsed < ReactionTime);

        return now;
    }

    private static async Task<bool?> IsPlayingAsync(TimeSpan timeout)
    {
        var (match, contexts) = await DataQueries.ResolveSourceAsync(
            new DataQuery(MatchTactic.Root, [], WithHumanAndTeam: true), timeout);

        return await MainThreadDispatcher.RunAcrossFramesAsync(
            () => PropertyRequest.Start(match, [IsPlayingPath], contexts),
            request => request.IsComplete,
            request =>
            {
                var value = request.PathBindings[0].Value as bool?;
                request.Dispose();
                return value;
            },
            timeout);
    }
}
