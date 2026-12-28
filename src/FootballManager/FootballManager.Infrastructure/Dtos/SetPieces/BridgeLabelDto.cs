namespace FootballManager.Infrastructure.Dtos.SetPieces;

/// <summary>An option of the set piece screen, whose value is a record of its own: only its label is read.</summary>
internal sealed class BridgeLabelDto
{
    public string? DisplayValue { get; set; }
}
