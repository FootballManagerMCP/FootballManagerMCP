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

public class SetPieceOrdersService(ISetPieceOrdersGameClient game) : ISetPieceOrdersService
{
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
            await new EditRun(game, setPiece, edit.Steps, apply, cancellationToken).RunAsync(changes, orders);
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
        var asked = Enum.GetValues<SetPieceOrder>().Where(order => changes.For(order) is { Count: > 0 }).ToList();

        if (asked.Count == 0)
        {
            errors.Add(new ValidationError("orders", ["Give at least one order to change."]));
        }

        foreach (var order in asked)
        {
            var ids = changes.For(order)!;
            var entries = orders.For(order);
            var unknown = ids.Where(id => entries.All(entry => entry.Id != id)).Distinct().ToList();

            if (ids.Distinct().Count() < ids.Count)
            {
                errors.Add(new ValidationError(order.ToString(), ["An id is listed more than once."]));
            }

            if (unknown.Count > 0)
            {
                errors.Add(new ValidationError(order.ToString(), [
                    $"Not in this order: {string.Join(", ", unknown)}. It has: " +
                    $"{string.Join(", ", entries.Select(entry => $"{entry.Name} ({entry.Id})"))}. The user adds players on the game's screen."
                ]));
            }
        }

        return errors;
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
                if (changes.For(order) is not { Count: > 0 } ids)
                {
                    continue;
                }

                var held = orders.For(order);
                var first = ids.Select(id => held.First(entry => entry.Id == id)).ToList();
                var wanted = first.Concat(held.Except(first)).ToList();
                var step = Step("Set piece order", Subject(order), Text(held), Text(wanted));

                if (SameOrder(held, wanted))
                {
                    Unchanged(step);
                    continue;
                }

                writes.Add(Write(step, async () => Text(await ReorderAsync(order, held, wanted))));
            }

            await WriteAllAsync(writes);
        }

        // One place at a time, like the screen's arrows. An order that doesn't come out as expected (the staff in charge
        // changed it meanwhile, say) stops the moves, and the caller sees the order the game holds.
        private async Task<List<SetPieceOrderEntry>> ReorderAsync(
            SetPieceOrder order, List<SetPieceOrderEntry> held, List<SetPieceOrderEntry> wanted)
        {
            var now = held;

            for (var place = 0; place < wanted.Count; place++)
            {
                for (var from = PlaceOf(now, wanted[place]); from > place; from--)
                {
                    var expected = MovedUp(now, from);
                    now = await game.MoveUpAsync(setPiece, order, now[from], cancellationToken);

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
