using System.Text.Json.Serialization;

namespace FootballManager.Infrastructure.Dtos.SetPieces;

/// <summary>A row of one of the set piece orders: a player, or a group of jobs with its players.</summary>
internal sealed class BridgeSetPieceOrderRowDto
{
    public BridgeReferenceDto? Player { get; set; }

    /// <summary>A taker's: the game's own number for the set piece, which isn't the one it's read by.</summary>
    [JsonPropertyName("SetPieceType")]
    public int? TakerType { get; set; }

    [JsonPropertyName("SetPieceCategoryType")]
    public int? Group { get; set; }

    public string? Name { get; set; }

    public List<BridgeReferenceDto>? Players { get; set; }

    /// <summary>The groups start with the taker's, which stays first.</summary>
    public bool? IsLocked { get; set; }
}
