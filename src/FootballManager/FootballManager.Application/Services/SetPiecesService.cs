using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.SetPieces;

namespace FootballManager.Application.Services;

public interface ISetPiecesService
{
    Task<Result<TeamSetPieces>> GetSetPiecesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Answers the game's set piece wizard, which replaces the team's routines, only when <paramref name="apply"/> is
    /// set. Questions left out get the staff's recommendation.
    /// </summary>
    Task<Result<SetPiecesEdit>> SetSetPiecesAsync(SetPieceChoices choices, bool apply, CancellationToken cancellationToken = default);
}

public class SetPiecesService(ISetPiecesGameClient game) : ISetPiecesService
{
    public async Task<Result<TeamSetPieces>> GetSetPiecesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return Result.Ok(await game.GetSetPiecesAsync(cancellationToken));
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<TeamSetPieces>(new GameUnavailableError(exception.Message));
        }
    }

    public async Task<Result<SetPiecesEdit>> SetSetPiecesAsync(
        SetPieceChoices choices, bool apply, CancellationToken cancellationToken = default)
    {
        var asked = choices.ByQuestion();
        var errors = Validate(asked);

        if (errors.Count > 0)
        {
            return Result.Fail<SetPiecesEdit>(errors);
        }

        if (!apply)
        {
            return Result.Ok(new SetPiecesEdit
            {
                Answers = asked.Select(choice => new SetPieceAnswer { Question = choice.Key, Answer = choice.Value }).ToList(),
                LeftToStaff = Enum.GetValues<SetPieceQuestion>().Except(asked.Keys).ToList()
            });
        }

        try
        {
            var answers = await game.RunWizardAsync(asked, cancellationToken);
            return Result.Ok(new SetPiecesEdit { Applied = true, Answers = answers, SetPieces = await ReadBackAsync(cancellationToken) });
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<SetPiecesEdit>(new GameUnavailableError(exception.Message));
        }
        catch (GameRejectedException exception)
        {
            return Result.Fail<SetPiecesEdit>(new ValidationError("game", [exception.Message]));
        }
    }

    private List<IError> Validate(Dictionary<SetPieceQuestion, string> asked)
    {
        return asked
            .Where(choice => !game.Answers[choice.Key].Contains(choice.Value))
            .Select(choice => (IError)new ValidationError(
                choice.Key.ToString(), [$"'{choice.Value}' isn't one of the answers: {string.Join(", ", game.Answers[choice.Key])}."]))
            .ToList();
    }

    // The routines are replaced by now: a game too busy to read them back mustn't make it look as if they weren't.
    private async Task<TeamSetPieces?> ReadBackAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await game.GetSetPiecesAsync(cancellationToken);
        }
        catch (GameUnavailableException)
        {
            return null;
        }
    }
}
