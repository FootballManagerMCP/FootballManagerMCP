using System.Diagnostics;
using FM.Match;
using FootballManager.Plugin.Data;
using Il2CppInterop.Runtime;
using SI.Core;
using UnityEngine;

namespace FootballManager.Plugin.Writes;

// The tactics screen of the user's match. While it's open the match runs in about real time, and it stays open until its
// "confirm changes" or "cancel" button is pressed. Both raise MatchCloseTacticalPanelEvent, which the match screen
// answers by confirming or dropping the changes and closing the tactics screen. The native events that confirm a
// change (EventFmxConfirmTacticalChanges, EventFmxTacticsScreenClosed) leave the screen itself open.
internal static class MatchTacticsScreen
{
    // How long the game is given to open the screen after a change, or to close it.
    private static readonly TimeSpan ReactionTime = TimeSpan.FromMilliseconds(1500);
    private static readonly TimeSpan PollDelay = TimeSpan.FromMilliseconds(100);

    public static Task<bool> IsOpenAsync()
    {
        return MainThreadDispatcher.RunAsync(() =>
        {
            foreach (var found in Resources.FindObjectsOfTypeAll(Il2CppType.Of<FMMatchUIComponent>()))
            {
                if (found.TryCast<FMMatchUIComponent>() is { } screen && screen.IsInTacticalChanges())
                {
                    return true;
                }
            }

            return false;
        });
    }

    /// <summary>Confirms the changes and closes the screen, as its button does. Only describes the screen unless told to
    /// send.</summary>
    public static async Task<string> ConfirmAsync(bool send)
    {
        await MatchTactic.EnsureOnScreenAsync();

        var before = await IsOpenAsync();
        var sent = send && before;

        if (sent)
        {
            await SendConfirmAsync();
        }

        return Json.Serialize(new Dictionary<string, object?>
        {
            ["openBefore"] = before,
            ["sent"] = sent,
            ["openAfter"] = sent ? !await BecomesAsync(open: false) : before
        });
    }

    /// <summary>Closes the screen if it opens in answer to a change just confirmed. Says whether it's still open.</summary>
    public static async Task<bool> CloseIfOpenedAsync()
    {
        if (!await BecomesAsync(open: true))
        {
            return false;
        }

        await SendConfirmAsync();
        return !await BecomesAsync(open: false);
    }

    private static Task<bool> SendConfirmAsync()
    {
        return MainThreadDispatcher.RunAsync(() =>
        {
            Subsystems.Get<EventSubsystem>().SendEvent(new MatchCloseTacticalPanelEvent
            {
                _ConfirmTacticalChanges_k__BackingField = true,
                _HasPendingTacticalChanges_k__BackingField = true
            });
            return true;
        });
    }

    private static async Task<bool> BecomesAsync(bool open)
    {
        var waited = Stopwatch.StartNew();

        while (await IsOpenAsync() != open)
        {
            if (waited.Elapsed >= ReactionTime)
            {
                return false;
            }

            await Task.Delay(PollDelay);
        }

        return true;
    }
}
