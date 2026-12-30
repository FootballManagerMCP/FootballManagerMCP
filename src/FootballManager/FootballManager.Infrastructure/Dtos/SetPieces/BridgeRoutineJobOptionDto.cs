namespace FootballManager.Infrastructure.Dtos.SetPieces;

internal sealed class BridgeRoutineJobOptionDto
{
    public BridgeLabelDto? RowData { get; set; }

    /// <summary>True when as many players as allowed hold the job.</summary>
    public bool? Disabled { get; set; }
}
