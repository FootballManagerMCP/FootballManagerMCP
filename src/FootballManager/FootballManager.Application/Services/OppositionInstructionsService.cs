using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.Tactics.Editing;
using FootballManager.Domain.Tactics.Opposition;

namespace FootballManager.Application.Services;

public interface IOppositionInstructionsService
{
    Task<Result<OppositionInstructions>> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Checks and plans the changes; writes them to the game only when <paramref name="apply"/> is set.</summary>
    Task<Result<OppositionInstructionsEdit>> SetAsync(
        List<OppositionPlayerChange> changes, bool apply, CancellationToken cancellationToken = default);
}

// Sets instructions for single opponents, never those per position: a user keeps those from match to match.
public class OppositionInstructionsService(IOppositionInstructionsGameClient game) : IOppositionInstructionsService
{
    private const string None = "None";

    public async Task<Result<OppositionInstructions>> GetAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return Result.Ok(await game.GetAsync(cancellationToken));
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<OppositionInstructions>(new GameUnavailableError(exception.Message));
        }
    }

    public async Task<Result<OppositionInstructionsEdit>> SetAsync(
        List<OppositionPlayerChange> changes, bool apply, CancellationToken cancellationToken = default)
    {
        try
        {
            var players = (await game.GetAsync(cancellationToken)).Players;
            var errors = Validate(changes, players);

            if (errors.Count > 0)
            {
                return Result.Fail<OppositionInstructionsEdit>(errors);
            }

            var edit = new OppositionInstructionsEdit { Applied = apply };
            await new EditRun(game, edit.Steps, apply, cancellationToken).RunAsync(changes, players);
            return Result.Ok(edit);
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<OppositionInstructionsEdit>(new GameUnavailableError(exception.Message));
        }
    }

    private List<IError> Validate(List<OppositionPlayerChange> changes, List<OppositionPlayer> players)
    {
        var errors = new List<IError>();

        void Add(string property, string message)
        {
            errors.Add(new ValidationError(property, [message]));
        }

        if (changes.Count == 0)
        {
            Add("players", "Name at least one player of the opponent.");
        }

        foreach (var duplicate in changes.GroupBy(change => change.PlayerId).Where(group => group.Count() > 1))
        {
            Add("players", $"Player {duplicate.Key} is listed {duplicate.Count()} times.");
        }

        for (var i = 0; i < changes.Count; i++)
        {
            var player = players.FirstOrDefault(candidate => candidate.PlayerId == changes[i].PlayerId);
            var asked = Asked(changes[i]).ToList();

            if (player is null)
            {
                Add($"players[{i}].playerId", players.Count == 0
                    ? "The game expects no line-up yet: there's no next opponent to give instructions for."
                    : $"The next opponent isn't expected to start player {changes[i].PlayerId}. Use one of: " +
                      $"{string.Join(", ", players.Select(candidate => $"{candidate.Name} ({candidate.PlayerId})"))}.");
            }
            else if (!player.UsesOwnInstructions)
            {
                Add($"players[{i}].playerId", $"{player.Name} follows the instructions of his position. Switch him to " +
                                              "instructions of his own on the game's opposition instructions screen first.");
            }

            if (asked.Count == 0)
            {
                Add($"players[{i}]", "Give at least one instruction.");
            }

            foreach (var (instruction, option) in asked.Where(ask => !game.Options[ask.Instruction].Contains(ask.Option)))
            {
                Add($"players[{i}].{instruction}", $"Unknown key '{option}'. Use one of: {string.Join(", ", game.Options[instruction])}.");
            }
        }

        return errors;
    }

    private static IEnumerable<(OppositionInstruction Instruction, string Option)> Asked(OppositionPlayerChange change)
    {
        return Enum.GetValues<OppositionInstruction>()
            .Where(instruction => change.Instructions.For(instruction) is not null)
            .Select(instruction => (instruction, change.Instructions.For(instruction)!));
    }

    private sealed class EditRun(
        IOppositionInstructionsGameClient game, List<TacticEditStep> steps, bool apply, CancellationToken cancellationToken)
        : StepRun(steps, apply)
    {
        public async Task RunAsync(List<OppositionPlayerChange> changes, List<OppositionPlayer> players)
        {
            var writes = new List<(TacticEditStep, Func<Task<string?>>)>();

            foreach (var change in changes)
            {
                var player = players.First(candidate => candidate.PlayerId == change.PlayerId);

                foreach (var (instruction, option) in Asked(change))
                {
                    var held = player.Instructions.For(instruction) ?? None;
                    var step = Step("Opposition instruction", $"{player.Name}: {instruction}", held, option);

                    if (held == option)
                    {
                        Unchanged(step);
                        continue;
                    }

                    writes.Add(Write(step, async () => (await game.SetAsync(player, instruction, option, cancellationToken)).After));
                }
            }

            await WriteAllAsync(writes);
        }
    }
}
