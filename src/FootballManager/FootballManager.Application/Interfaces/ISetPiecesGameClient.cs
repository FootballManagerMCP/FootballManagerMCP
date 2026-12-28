using FootballManager.Domain.SetPieces;

namespace FootballManager.Application.Interfaces;

public interface ISetPiecesGameClient
{
    /// <summary>The answers the game's wizard offers to each question, by key.</summary>
    IReadOnlyDictionary<SetPieceQuestion, List<string>> Answers { get; }

    Task<TeamSetPieces> GetSetPiecesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the game's set piece wizard, which replaces every routine once its last question is answered. Questions
    /// missing from <paramref name="choices"/> get the staff's recommendation. Returns all the answers given.
    /// </summary>
    Task<List<SetPieceAnswer>> RunWizardAsync(
        IReadOnlyDictionary<SetPieceQuestion, string> choices, CancellationToken cancellationToken = default);
}
