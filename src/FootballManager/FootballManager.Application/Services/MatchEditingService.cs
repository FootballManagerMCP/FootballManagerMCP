using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.Matches.Editing;
using FootballManager.Domain.Tactics.Editing;

namespace FootballManager.Application.Services;

public interface IMatchEditingService
{
    /// <summary>
    /// Checks and plans changes to the user's match being played; writes them to the game only when
    /// <paramref name="apply"/> is set. Not found when no match is being played.
    /// </summary>
    Task<Result<MatchEdit>> ChangeMatchAsync(MatchChanges changes, bool apply, CancellationToken cancellationToken = default);
}

// Changes the user's match while it's being played, as they would from the match screen: the mentality and the team
// instructions, which the game takes at once, then the substitutions, which it makes together. The first failed write
// stops the rest.
public class MatchEditingService(IMatchEditorGameClient game) : IMatchEditingService
{
    public async Task<Result<MatchEdit>> ChangeMatchAsync(
        MatchChanges changes, bool apply, CancellationToken cancellationToken = default)
    {
        try
        {
            var match = await game.GetMatchAsync(cancellationToken);

            if (match is null)
            {
                return Result.Fail<MatchEdit>(new EntityDoesNotExistError());
            }

            var errors = Validate(changes, match);

            if (errors.Count > 0)
            {
                return Result.Fail<MatchEdit>(errors);
            }

            var edit = new MatchEdit { Opponent = match.Opponent, Clock = match.Clock, Period = match.Period, Applied = apply };

            await new EditRun(game, edit, apply, cancellationToken).RunAsync(changes, match);
            return Result.Ok(edit);
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<MatchEdit>(new GameUnavailableError(exception.Message));
        }
    }

    private static List<IError> Validate(MatchChanges changes, EditableMatch match)
    {
        var errors = new List<IError>();

        void Add(string property, string message)
        {
            errors.Add(new ValidationError(property, [message]));
        }

        void Check(string property, string key, IEnumerable<TacticOption> choices)
        {
            var keys = choices.Select(choice => choice.Key).ToList();

            if (!keys.Contains(key))
            {
                Add(property, $"Unknown key '{key}'. Use one of: {string.Join(", ", keys)}.");
            }
        }

        if (changes.Mentality is null && changes.TeamInstructions.Count == 0 && changes.Substitutions.Count == 0)
        {
            Add("changes", "Nothing to change: give a mentality, team instructions or substitutions.");
        }

        if (changes.Mentality is { } mentality)
        {
            Check("mentality", mentality, match.Mentalities);
        }

        if (changes.TeamInstructions.Count > 0 && match.TeamInstructions.Count == 0)
        {
            Add("teamInstructions", "The game hasn't built its list of team instructions yet: open its tactics screen once, then try again.");
        }
        else
        {
            foreach (var (key, option) in changes.TeamInstructions)
            {
                if (match.TeamInstructions.FirstOrDefault(instruction => instruction.Key == key) is { } instruction)
                {
                    Check($"teamInstructions.{key}", option, instruction.Options);
                }
                else
                {
                    Add($"teamInstructions.{key}",
                        $"Unknown team instruction. Use one of: {string.Join(", ", match.TeamInstructions.Select(i => i.Key))}.");
                }
            }
        }

        ValidateSubstitutions(changes.Substitutions, match, Add);
        return errors;
    }

    // How many substitutions are left is the game's to say: it refuses one too many.
    private static void ValidateSubstitutions(
        List<SubstitutionChange> substitutions, EditableMatch match, Action<string, string> add)
    {
        var named = substitutions.SelectMany(change => new[] { change.PlayerOff, change.PlayerOn });

        foreach (var repeated in named.GroupBy(id => id).Where(group => group.Count() > 1))
        {
            add("substitutions", $"{Name(match, repeated.Key)} is named {repeated.Count()} times: a player can only be in one substitution.");
        }

        for (var i = 0; i < substitutions.Count; i++)
        {
            var off = Place(match, substitutions[i].PlayerOff);
            var on = Place(match, substitutions[i].PlayerOn);

            if (off is not { IsOnPitch: true })
            {
                add($"substitutions[{i}].playerOff",
                    $"{Name(match, substitutions[i].PlayerOff)} isn't on the pitch. On it: {List(match.Places.Where(place => place.IsOnPitch))}.");
            }

            if (on is null || on.HasPlayed)
            {
                add($"substitutions[{i}].playerOn",
                    $"{Name(match, substitutions[i].PlayerOn)} {(on is null ? "isn't in the matchday squad" : "has already played")}. " +
                    $"Still on the bench: {List(match.Places.Where(place => !place.HasPlayed))}.");
            }
        }
    }

    private static MatchPlace? Place(EditableMatch match, int playerId)
    {
        return match.Places.FirstOrDefault(place => place.PlayerId == playerId);
    }

    private static string Name(EditableMatch match, int playerId)
    {
        return Place(match, playerId)?.Name ?? $"Player {playerId}";
    }

    private static string List(IEnumerable<MatchPlace> places)
    {
        var players = places.Select(place => $"{place.Name} ({place.PlayerId})").ToList();
        return players.Count == 0 ? "nobody" : string.Join(", ", players);
    }

    private sealed class EditRun(IMatchEditorGameClient game, MatchEdit edit, bool apply, CancellationToken cancellationToken)
        : StepRun(edit.Steps, apply)
    {
        public async Task RunAsync(MatchChanges changes, EditableMatch match)
        {
            if (changes.Mentality is { } mentality)
            {
                await SetAsync(Step("Mentality", null, match.Mentality, mentality), () => game.SetMentalityAsync(mentality, cancellationToken));
            }

            foreach (var (instruction, option) in changes.TeamInstructions)
            {
                var current = match.TeamInstructions.First(entry => entry.Key == instruction).Current;

                await SetAsync(Step("Team instruction", instruction, current, option),
                    () => game.SetTeamInstructionAsync(instruction, option, cancellationToken));
            }

            if (changes.Substitutions.Count > 0)
            {
                await SubstituteAsync(changes.Substitutions, match);
            }
        }

        private async Task SetAsync(TacticEditStep step, Func<Task<WriteOutcome>> write)
        {
            if (step.From == step.To)
            {
                Unchanged(step);
                return;
            }

            await WriteAsync(step, async () => (await write()).After);
        }

        // All of them in one write, so they either go together or, when the game refuses, not at all. The places say
        // afterwards who is on the pitch.
        private async Task SubstituteAsync(List<SubstitutionChange> substitutions, EditableMatch match)
        {
            var planned = substitutions
                .Select(change => (Off: Place(match, change.PlayerOff)!, On: Place(match, change.PlayerOn)!))
                .Select(change => (change.Off, change.On, Step: Step("Substitution", change.Off.Position, change.Off.Name, change.On.Name)))
                .ToList();

            edit.Notes.Add("The game makes substitutions at the next stoppage, and they can't be undone.");

            if (!Apply || Stopped)
            {
                await WriteAllAsync(planned.Select(change => Write(change.Step, () => Task.FromResult<string?>(null))).ToList());
                return;
            }

            edit.Steps.AddRange(planned.Select(change => change.Step));

            void FailAll(string problem)
            {
                foreach (var (_, _, step) in planned)
                {
                    step.Status = EditStepStatus.Failed;
                    step.Detail = problem;
                }
            }

            try
            {
                await game.SubstituteAsync(planned.Select(change => (change.Off.Index, change.On.Index)).ToList(), cancellationToken);

                var places = await game.GetPlacesAsync(cancellationToken);

                foreach (var (off, on, step) in planned)
                {
                    var made = places.Any(place => place.PlayerId == on.PlayerId && place.IsOnPitch)
                               && !places.Any(place => place.PlayerId == off.PlayerId && place.IsOnPitch);

                    step.Status = made ? EditStepStatus.Done : EditStepStatus.Failed;
                    step.Detail = made ? null : "The game didn't take it: no substitutions left, or the player can't be replaced.";
                }
            }
            catch (GameRejectedException exception)
            {
                FailAll(exception.Message);
            }
            catch (GameUnavailableException exception)
            {
                // The game may have taken them before it stopped answering: sending them again could make others.
                FailAll($"The game stopped answering ({exception.Message}), so they may have been made: check get_live_match before trying again.");
            }
        }
    }
}
