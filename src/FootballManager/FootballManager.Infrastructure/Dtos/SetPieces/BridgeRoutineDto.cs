using System.Text.Json.Serialization;

namespace FootballManager.Infrastructure.Dtos.SetPieces;

/// <summary>A set piece's routine, for one side of the pitch.</summary>
internal sealed class BridgeRoutineDto
{
    /// <summary>How many routines the set piece has: 0 before the wizard has been run.</summary>
    [JsonPropertyName("SetPieceRoutineCount")]
    public int? Count { get; set; }

    [JsonPropertyName("SetPieceTaker")]
    public BridgeReferenceDto? Taker { get; set; }

    [JsonPropertyName("SetPieceStrategy")]
    public int? Strategy { get; set; }

    [JsonPropertyName("SetPieceStrategyDropdownValue")]
    public BridgeLabelDto? StrategyLabel { get; set; }

    /// <summary>One of <see cref="DeliveryOptions"/>, or a value that isn't among them when there's no choice.</summary>
    [JsonPropertyName("SetPieceDeliveryType")]
    public int? Delivery { get; set; }

    [JsonPropertyName("DeliveryTypeDropdown")]
    public List<BridgeOptionDto>? DeliveryOptions { get; set; }

    /// <summary>The team's own throw-ins: a layout, whose players have no job of their own.</summary>
    [JsonPropertyName("UseThrowInLayout")]
    public bool? UsesThrowInLayout { get; set; }

    [JsonPropertyName("RoutinePresetName")]
    public string? Preset { get; set; }

    [JsonPropertyName("InTheBoxList")]
    public List<BridgeRoutineCategoryDto>? InTheBox { get; set; }

    [JsonPropertyName("OutTheBoxList")]
    public List<BridgeRoutineCategoryDto>? OutOfTheBox { get; set; }
}
