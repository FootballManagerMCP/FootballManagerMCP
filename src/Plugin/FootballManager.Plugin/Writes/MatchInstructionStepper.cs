using FM.GamePlugin;
using FootballManager.Plugin.Data;
using SI.Core;

namespace FootballManager.Plugin.Writes;

// Steps a team instruction of the user's match up or down, the way the match screen's quick changes do, as recorded on
// FM27 during a live cup match: one EventFmxQuickChangeTacticInstructionIncrement (or ...Decrement) on the match tactic
// per step, carrying the instruction's id (its TeamInstructionID, as /instructions lists them) as a signed number. No
// confirm follows: the change goes straight to the match tactic. The answer reads the option the tactic holds before
// and after, so it says where the steps landed (at either end of the options, a step may do nothing).
internal static class MatchInstructionStepper
{
    private const string OptionPath = "SelectedTeamInstructionOption";
    private const string InstructionIdContext = "TeamInstructionID";
    private const int InstructionIdCount = 33;
    private const int MaxSteps = 4;

    // Time between the steps, as between two clicks, and for the game to take the last one.
    private static readonly TimeSpan StepDelay = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(500);

    /// <summary>Moves team instruction <paramref name="instruction"/> by <paramref name="steps"/> (up when positive).
    /// Only describes what it would send unless told to send.</summary>
    public static async Task<string> StepAsync(int instruction, int steps, bool send, TimeSpan timeout)
    {
        if (instruction is < 0 or >= InstructionIdCount)
        {
            throw new ArgumentException($"id is a team instruction's id (teamInstructionId in /instructions), 0 to {InstructionIdCount - 1}; got {instruction}.");
        }

        if (steps == 0 || Math.Abs(steps) > MaxSteps)
        {
            throw new ArgumentException($"steps is how far to move the instruction, -{MaxSteps} to {MaxSteps} and not 0; got {steps}.");
        }

        var (tactic, contexts) = await MatchTactic.ResolveAsync(timeout);
        var instructionContexts = contexts.Append(new ContextLiteral(InstructionIdContext, instruction).ToRequestContext()).ToList();
        var before = await ReadOptionAsync(tactic, instructionContexts, timeout);
        var id = steps > 0
            ? InteropEventIDs.EventFmxQuickChangeTacticInstructionIncrement
            : InteropEventIDs.EventFmxQuickChangeTacticInstructionDecrement;
        object? after = null;

        if (send)
        {
            for (var step = 0; step < Math.Abs(steps); step++)
            {
                if (step > 0)
                {
                    await Task.Delay(StepDelay);
                }

                await MainThreadDispatcher.RunAsync(() =>
                {
                    MatchTactic.Send(id, tactic, TypedValue.Create(instruction));
                    return true;
                });
            }

            await Task.Delay(SettleTime);
            after = await ReadOptionAsync(tactic, instructionContexts, timeout);
        }

        return Json.Serialize(new Dictionary<string, object?>
        {
            ["event"] = id.ToString(),
            ["sent"] = send,
            ["teamInstructionId"] = instruction,
            ["steps"] = steps,
            ["before"] = before,
            ["after"] = after,
            ["changed"] = send ? Json.Compact(before) != Json.Compact(after) : null
        });
    }

    private static Task<object?> ReadOptionAsync(TypedValue tactic, IReadOnlyList<RequestContext> contexts, TimeSpan timeout)
    {
        return MainThreadDispatcher.RunAcrossFramesAsync(
            () => PropertyRequest.Start(tactic, [OptionPath], contexts),
            request => request.IsComplete,
            request =>
            {
                var value = request.PathBindings[0].Value;
                request.Dispose();
                return value;
            },
            timeout);
    }
}
