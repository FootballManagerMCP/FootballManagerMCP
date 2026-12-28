using FootballManager.Application.Exceptions;
using FootballManager.Domain.Tactics.Editing;

namespace FootballManager.Application.Services;

// Runs an edit's writes to the game as steps, in order, or only plans them. The first failed step stops the rest.
internal abstract class StepRun(List<TacticEditStep> steps, bool apply)
{
    /// <summary>False for a dry run, which writes nothing.</summary>
    protected bool Apply => apply;

    /// <summary>A step failed: nothing after it is written.</summary>
    protected bool Stopped { get; set; }

    protected Task WriteAsync(TacticEditStep step, Func<Task<string?>> write)
    {
        return WriteAllAsync([Write(step, write)]);
    }

    // One write at a time: the game drops writes to the same property that arrive together (nine roles sent at once
    // left eight unchanged). Each returns the key the game holds afterwards, or null when it can't say;
    // holding anything other than the step's target is a failure, and stops the edit.
    protected async Task WriteAllAsync(IReadOnlyCollection<(TacticEditStep Step, Func<Task<string?>> Write)> writes)
    {
        steps.AddRange(writes.Select(write => write.Step));

        foreach (var (step, write) in writes)
        {
            if (!apply || Stopped)
            {
                step.Status = apply ? EditStepStatus.Skipped : EditStepStatus.Planned;
                continue;
            }

            try
            {
                var after = await write();
                var kept = after is not null && step.To is not null && after != step.To;

                step.Status = kept ? EditStepStatus.Failed : EditStepStatus.Done;

                if (kept)
                {
                    step.Detail = $"The game holds {after} instead.";
                }
            }
            catch (Exception exception) when (exception is GameRejectedException or GameUnavailableException)
            {
                step.Status = EditStepStatus.Failed;
                step.Detail = exception.Message;
            }

            Stopped |= step.Status == EditStepStatus.Failed;
        }
    }

    // A step asked for that the game already holds, in a run or a dry run alike: nothing is written.
    protected void Unchanged(TacticEditStep step, string? detail = null)
    {
        step.Status = EditStepStatus.Unchanged;
        step.Detail = detail;
        steps.Add(step);
    }

    // A step found impossible before writing, in a run or a dry run alike: nothing after it is written.
    protected void Fail(TacticEditStep step, string problem)
    {
        step.Status = EditStepStatus.Failed;
        step.Detail = problem;
        steps.Add(step);
        Stopped = true;
    }

    protected static (TacticEditStep, Func<Task<string?>>) Write(TacticEditStep step, Func<Task<string?>> write)
    {
        return (step, write);
    }

    protected static TacticEditStep Step(string action, string? subject, string? from, string? to)
    {
        return new TacticEditStep { Action = action, Subject = subject, From = from, To = to };
    }
}
