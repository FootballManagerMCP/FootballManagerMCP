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
}
