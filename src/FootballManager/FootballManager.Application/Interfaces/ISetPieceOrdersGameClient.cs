using FootballManager.Domain.SetPieces;

namespace FootballManager.Application.Interfaces;

public interface ISetPieceOrdersGameClient
{
    /// <summary>The set pieces with orders of their own: the attacking ones.</summary>
    IReadOnlyCollection<SetPieceType> SetPieces { get; }

    Task<SetPieceOrders> GetAsync(SetPieceType setPiece, CancellationToken cancellationToken = default);

    /// <summary>Moves an entry one place up in its order. Returns the order the game then holds.</summary>
    Task<List<SetPieceOrderEntry>> MoveUpAsync(
        SetPieceType setPiece, SetPieceOrder order, SetPieceOrderEntry entry, CancellationToken cancellationToken = default);

    /// <summary>Makes the player a taker with that foot, in the place the game gives them.</summary>
    Task<List<SetPieceOrderEntry>> AddTakerAsync(
        SetPieceType setPiece, SetPieceOrder order, SetPieceOrderEntry player, CancellationToken cancellationToken = default);

    Task<List<SetPieceOrderEntry>> RemoveTakerAsync(
        SetPieceType setPiece, SetPieceOrder order, SetPieceOrderEntry taker, CancellationToken cancellationToken = default);

    /// <summary>Moves a player one place up within a group of jobs. Returns the group's players then.</summary>
    Task<List<SetPieceOrderEntry>> MovePlayerUpAsync(
        SetPieceType setPiece, SetPieceOrderEntry group, SetPieceOrderEntry player, CancellationToken cancellationToken = default);

    /// <summary>Gives a player one of his options that isn't taken. Returns everyone's jobs then.</summary>
    Task<List<SetPiecePlayerJob>> SetJobAsync(
        SetPieceType setPiece, SetPiecePlayerJob player, string job, CancellationToken cancellationToken = default);
}
