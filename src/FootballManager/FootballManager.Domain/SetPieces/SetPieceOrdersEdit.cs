using FootballManager.Domain.Tactics.Editing;

namespace FootballManager.Domain.SetPieces;

/// <summary>A change of set piece orders: the steps it takes, and what they did or would do.</summary>
public class SetPieceOrdersEdit
{
    /// <summary>False for a dry run, which only plans.</summary>
    public bool Applied { get; set; }

    public List<TacticEditStep> Steps { get; set; } = [];
    public List<string> Notes { get; set; } = [];
}
