using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.SetPieces;
using FootballManager.Domain.Tactics.Editing;

namespace FootballManager.Application.Services;

public interface ISetPieceOrdersService
{
    Task<Result<SetPieceOrders>> GetAsync(SetPieceType setPiece, CancellationToken cancellationToken = default);

    /// <summary>Checks and plans the changes; writes them to the game only when <paramref name="apply"/> is set.</summary>
    Task<Result<SetPieceOrdersEdit>> SetAsync(
        SetPieceType setPiece, SetPieceOrderChanges changes, bool apply, CancellationToken cancellationToken = default);
}

public class SetPieceOrdersService(ISetPieceOrdersGameClient game, ITacticKeeper keeper) : ISetPieceOrdersService
{
    private const string KeepsTactic =
        "The game can undo recent changes to the tactic and the opposition instructions with this change: applying it sets them again.";
    private const string OneRoutine =
        "This changes the set piece's first routine only. The players are those of the left side: another taker on the right can " +
        "leave the same job to someone else.";

    public async Task<Result<SetPieceOrders>> GetAsync(SetPieceType setPiece, CancellationToken cancellationToken = default)
    {
        if (!game.SetPieces.Contains(setPiece))
        {
            return Result.Fail<SetPieceOrders>(UnknownSetPiece(setPiece));
        }

        try
        {
            return Result.Ok(await game.GetAsync(setPiece, cancellationToken));
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<SetPieceOrders>(new GameUnavailableError(exception.Message));
        }
    }

    public async Task<Result<SetPieceOrdersEdit>> SetAsync(
        SetPieceType setPiece, SetPieceOrderChanges changes, bool apply, CancellationToken cancellationToken = default)
    {
        if (!game.SetPieces.Contains(setPiece))
        {
            return Result.Fail<SetPieceOrdersEdit>(UnknownSetPiece(setPiece));
        }

        try
        {
            var orders = await game.GetAsync(setPiece, cancellationToken);
            var errors = Validate(changes, orders);

            if (errors.Count > 0)
            {
                return Result.Fail<SetPieceOrdersEdit>(errors);
            }

            var edit = new SetPieceOrdersEdit { Applied = apply };
            await new EditRun(game, setPiece, edit.Steps, false, cancellationToken).RunAsync(changes, orders);

            if (edit.Steps.All(step => step.Status == EditStepStatus.Unchanged))
            {
                return Result.Ok(edit);
            }

            if (changes.Jobs is { Count: > 0 })
            {
                edit.Notes.Add(OneRoutine);
            }

            if (!apply)
            {
                edit.Notes.Add(KeepsTactic);
                return Result.Ok(edit);
            }

            var kept = await keeper.ReadAsync(cancellationToken);
            edit.Steps.Clear();

            try
            {
                await new EditRun(game, setPiece, edit.Steps, true, cancellationToken).RunAsync(changes, orders);
            }
            finally
            {
                // Not cancellable: the tactic has to come back whatever happened to the request.
                edit.Notes.AddRange(await keeper.PutBackAsync(kept, CancellationToken.None));
            }

            return Result.Ok(edit);
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<SetPieceOrdersEdit>(new GameUnavailableError(exception.Message));
        }
    }

    private ValidationError UnknownSetPiece(SetPieceType setPiece)
    {
        return new ValidationError("setPiece", [$"{setPiece} has no orders. Use one of: {string.Join(", ", game.SetPieces)}."]);
    }

    private static List<IError> Validate(SetPieceOrderChanges changes, SetPieceOrders orders)
    {
        var errors = new List<IError>();
        var asked = Enum.GetValues<SetPieceOrder>().Where(order => IsAsked(changes, order)).ToList();

        var asksOrder = asked.Count > 0 || changes is not { JobGroup: null, JobGroupPlayers: null };

        if (changes.Jobs is { Count: > 0 } jobs)
        {
            if (asksOrder)
            {
                errors.Add(new ValidationError(nameof(changes.Jobs), [
                    "An order decides who gets which job: change the orders first, then the jobs with a call of their own."
                ]));
            }

            CheckJobs(errors, jobs, orders.Jobs);
        }
        else if (!asksOrder)
        {
            errors.Add(new ValidationError("orders", ["Give at least one order or job to change."]));
        }

        foreach (var order in asked)
        {
            var ids = changes.For(order) ?? [];
            var removed = changes.RemovedFrom(order);
            var held = orders.For(order);
            var isTakers = order is SetPieceOrder.LeftFootedTakers or SetPieceOrder.RightFootedTakers;

            Check(errors, order.ToString(), ids, isTakers ? [.. held, .. orders.Squad] : held);
            Check(errors, $"Removed{order}", removed, held);

            if (ids.Intersect(removed).Any())
            {
                errors.Add(new ValidationError(order.ToString(), ["An id is both listed and removed."]));
            }

            if (removed.Count > 0 && ids.Count == 0 && held.All(entry => entry.Id is { } id && removed.Contains(id)))
            {
                errors.Add(new ValidationError($"Removed{order}", ["At least one taker has to stay."]));
            }
        }

        if (changes.JobGroup is not null || changes.JobGroupPlayers is not null)
        {
            var group = orders.JobGroups.Find(entry => entry.Id == changes.JobGroup);

            if (group is null || changes.JobGroupPlayers is not { Count: > 0 } players)
            {
                errors.Add(new ValidationError(nameof(changes.JobGroup), [
                    $"Give a group of jobs and the players to put first in it. The groups: {Listed(orders.JobGroups)}."
                ]));
            }
            else
            {
                Check(errors, nameof(changes.JobGroupPlayers), players, group.Players);
            }
        }

        return errors;
    }

    private static void CheckJobs(List<IError> errors, List<SetPieceJobChange> changes, List<SetPiecePlayerJob> held)
    {
        void Add(string message)
        {
            errors.Add(new ValidationError(nameof(SetPieceOrderChanges.Jobs), [message]));
        }

        if (changes.DistinctBy(change => change.PlayerId).Count() < changes.Count)
        {
            Add("A player is listed more than once.");
            return;
        }

        foreach (var change in changes)
        {
            var player = held.Find(entry => entry.PlayerId == change.PlayerId);

            if (player is null)
            {
                Add($"Player {change.PlayerId} has no job in this routine. Those with one: " +
                    $"{string.Join(", ", held.Select(entry => $"{entry.PlayerName} ({entry.PlayerId})"))}.");
                continue;
            }

            if (player.Job == change.Job)
            {
                continue;
            }

            var option = player.Options.Find(choice => choice.Job == change.Job);

            if (option is null)
            {
                Add($"{player.PlayerName} can't be given '{change.Job}'. He can have: {string.Join(", ", player.Options.Select(choice => choice.Job))}.");
            }
            else if (option.IsTaken)
            {
                var holders = held.Where(entry => entry.Job == change.Job).ToList();

                if (!holders.Any(holder => changes.Any(other => other.PlayerId == holder.PlayerId && other.Job != change.Job)))
                {
                    Add($"'{change.Job}' is taken by {string.Join(", ", holders.Select(holder => holder.PlayerName))}: " +
                        "give one of them another job in the same call.");
                }
            }
        }
    }

    private static bool IsAsked(SetPieceOrderChanges changes, SetPieceOrder order)
    {
        return changes.For(order) is { Count: > 0 } || changes.RemovedFrom(order).Count > 0;
    }

    private static void Check(List<IError> errors, string name, List<int> ids, List<SetPieceOrderEntry> entries)
    {
        var unknown = ids.Where(id => entries.All(entry => entry.Id != id)).Distinct().ToList();

        if (ids.Distinct().Count() < ids.Count)
        {
            errors.Add(new ValidationError(name, ["An id is listed more than once."]));
        }

        if (unknown.Count > 0)
        {
            errors.Add(new ValidationError(name, [
                $"Not one to choose from: {string.Join(", ", unknown)}. These are: {Listed(entries.DistinctBy(entry => entry.Key))}."
            ]));
        }
    }

    private static string Listed(IEnumerable<SetPieceOrderEntry> entries)
    {
        return string.Join(", ", entries.Select(entry => $"{entry.Name} ({entry.Id})"));
    }

    private sealed class EditRun(
        ISetPieceOrdersGameClient game, SetPieceType setPiece, List<TacticEditStep> steps, bool apply, CancellationToken cancellationToken)
        : StepRun(steps, apply)
    {
        public async Task RunAsync(SetPieceOrderChanges changes, SetPieceOrders orders)
        {
            var writes = new List<(TacticEditStep, Func<Task<string?>>)>();

            foreach (var order in Enum.GetValues<SetPieceOrder>())
            {
                if (!IsAsked(changes, order))
                {
                    continue;
                }

                var held = orders.For(order);
                var removed = changes.RemovedFrom(order);
                var staying = held.Where(entry => entry.Id is not { } id || !removed.Contains(id)).ToList();
                Plan(writes, Subject(order), held, Wanted(changes.For(order) ?? [], staying, orders.Squad), wanted => ChangeAsync(order, held, wanted));
            }

            if (changes is { JobGroup: { } groupId, JobGroupPlayers: { } players })
            {
                var group = orders.JobGroups.First(entry => entry.Id == groupId);
                Plan(
                    writes, $"{setPiece}: {group.Name}", group.Players, Wanted(players, group.Players, []),
                    wanted => ReorderAsync(
                        group.Players, wanted, player => game.MovePlayerUpAsync(setPiece, group, player, cancellationToken)));
            }

            if (changes.Jobs is { Count: > 0 } jobs)
            {
                PlanJobs(writes, jobs, orders.Jobs);
            }

            await WriteAllAsync(writes);
        }

        private void PlanJobs(
            List<(TacticEditStep, Func<Task<string?>>)> writes, List<SetPieceJobChange> jobs, List<SetPiecePlayerJob> held)
        {
            string Text(Func<SetPieceJobChange, string?> job)
            {
                return string.Join(", ", jobs.Select(change => $"{held.First(entry => entry.PlayerId == change.PlayerId).PlayerName}: {job(change)}"));
            }

            var step = Step("Set piece jobs", $"{setPiece}", Text(change => JobOf(held, change)), Text(change => change.Job));

            if (jobs.All(change => JobOf(held, change) == change.Job))
            {
                Unchanged(step);
                return;
            }

            writes.Add(Write(step, async () =>
            {
                var now = await GiveJobsAsync(jobs, held);
                return Text(change => JobOf(now, change));
            }));
        }

        // One player at a time, a job that's free first. When players trade jobs that are all taken, one of them waits in
        // another job, once each. A job the game doesn't give stops the rest.
        private async Task<List<SetPiecePlayerJob>> GiveJobsAsync(List<SetPieceJobChange> jobs, List<SetPiecePlayerJob> held)
        {
            var now = held;
            var parked = new HashSet<int>();

            while (jobs.Where(change => JobOf(now, change) != change.Job).ToList() is { Count: > 0 } left)
            {
                var (player, job) = left.Select(change => (Player: Of(now, change), change.Job)).FirstOrDefault(next => IsFree(next.Player, next.Job));

                if (player is null)
                {
                    player = left.Select(change => Of(now, change))
                        .FirstOrDefault(waiting => !parked.Contains(waiting.Key) && left.Any(change => change.Job == waiting.Job));
                    job = player?.Options.Find(option => !option.IsTaken && option.Job != player.Job)?.Job;

                    if (player is null || job is null)
                    {
                        return now;
                    }

                    parked.Add(player.Key);
                }

                now = await game.SetJobAsync(setPiece, player, job!, cancellationToken);

                if (now.Find(entry => entry.Key == player.Key)?.Job != job)
                {
                    return now;
                }
            }

            return now;
        }

        private static bool IsFree(SetPiecePlayerJob player, string job)
        {
            return player.Options.Any(option => option.Job == job && !option.IsTaken);
        }

        private static SetPiecePlayerJob Of(List<SetPiecePlayerJob> jobs, SetPieceJobChange change)
        {
            return jobs.First(entry => entry.PlayerId == change.PlayerId);
        }

        private static string? JobOf(List<SetPiecePlayerJob> jobs, SetPieceJobChange change)
        {
            return jobs.Find(entry => entry.PlayerId == change.PlayerId)?.Job;
        }

        private void Plan(
            List<(TacticEditStep, Func<Task<string?>>)> writes, string subject, List<SetPieceOrderEntry> held, List<SetPieceOrderEntry> wanted,
            Func<List<SetPieceOrderEntry>, Task<List<SetPieceOrderEntry>>> change)
        {
            var step = Step("Set piece order", subject, Text(held), Text(wanted));

            if (SameOrder(held, wanted))
            {
                Unchanged(step);
                return;
            }

            writes.Add(Write(step, async () => Text(await change(wanted))));
        }

        // Those named come first, the rest follow as they were.
        private static List<SetPieceOrderEntry> Wanted(List<int> ids, List<SetPieceOrderEntry> held, List<SetPieceOrderEntry> others)
        {
            var first = ids.Select(id => held.Concat(others).First(entry => entry.Id == id)).ToList();
            return first.Concat(held.Except(first)).ToList();
        }

        // In, out (so the list never empties), then the order. A change that doesn't come out as expected stops the rest, like a move.
        private async Task<List<SetPieceOrderEntry>> ChangeAsync(
            SetPieceOrder order, List<SetPieceOrderEntry> held, List<SetPieceOrderEntry> wanted)
        {
            var now = held;

            foreach (var player in wanted.Where(entry => PlaceOf(held, entry) < 0))
            {
                now = await game.AddTakerAsync(setPiece, order, player, cancellationToken);

                if (PlaceOf(now, player) < 0)
                {
                    return now;
                }
            }

            foreach (var taker in held.Where(entry => PlaceOf(wanted, entry) < 0))
            {
                now = await game.RemoveTakerAsync(setPiece, order, taker, cancellationToken);

                if (PlaceOf(now, taker) >= 0)
                {
                    return now;
                }
            }

            return await ReorderAsync(now, wanted, entry => game.MoveUpAsync(setPiece, order, entry, cancellationToken));
        }

        // One place at a time, like the screen's arrows. An order that doesn't come out as expected (the staff in charge
        // changed it meanwhile, say) stops the moves, and the caller sees the order the game holds.
        private static async Task<List<SetPieceOrderEntry>> ReorderAsync(
            List<SetPieceOrderEntry> held, List<SetPieceOrderEntry> wanted,
            Func<SetPieceOrderEntry, Task<List<SetPieceOrderEntry>>> moveUp)
        {
            var now = held;

            for (var place = 0; place < wanted.Count; place++)
            {
                for (var from = PlaceOf(now, wanted[place]); from > place; from--)
                {
                    var expected = MovedUp(now, from);
                    now = await moveUp(now[from]);

                    if (!SameOrder(now, expected))
                    {
                        return now;
                    }
                }
            }

            return now;
        }

        private string Subject(SetPieceOrder order)
        {
            return order == SetPieceOrder.PenaltyTakers ? order.ToString() : $"{setPiece}: {order}";
        }

        private static int PlaceOf(List<SetPieceOrderEntry> entries, SetPieceOrderEntry entry)
        {
            return entries.FindIndex(candidate => candidate.Key == entry.Key);
        }

        private static List<SetPieceOrderEntry> MovedUp(List<SetPieceOrderEntry> entries, int from)
        {
            return [.. entries[..(from - 1)], entries[from], entries[from - 1], .. entries[(from + 1)..]];
        }

        private static bool SameOrder(List<SetPieceOrderEntry> one, List<SetPieceOrderEntry> other)
        {
            return one.Select(entry => entry.Key).SequenceEqual(other.Select(entry => entry.Key));
        }

        private static string Text(List<SetPieceOrderEntry> entries)
        {
            return string.Join(", ", entries.Select(entry => entry.Name));
        }
    }
}
