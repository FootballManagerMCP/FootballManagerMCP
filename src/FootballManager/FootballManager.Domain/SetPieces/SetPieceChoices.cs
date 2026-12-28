namespace FootballManager.Domain.SetPieces;

/// <summary>What to answer the set piece wizard, by key. A question left out gets the staff's recommendation.</summary>
public class SetPieceChoices
{
    public string? Delivery { get; set; }
    public string? Cross { get; set; }
    public string? AttackingBalance { get; set; }
    public string? Marking { get; set; }
    public string? Posts { get; set; }
    public string? DefensiveBalance { get; set; }

    /// <summary>The questions answered, with their answer's key.</summary>
    public Dictionary<SetPieceQuestion, string> ByQuestion()
    {
        var all = new Dictionary<SetPieceQuestion, string?>
        {
            [SetPieceQuestion.Delivery] = Delivery,
            [SetPieceQuestion.Cross] = Cross,
            [SetPieceQuestion.AttackingBalance] = AttackingBalance,
            [SetPieceQuestion.Marking] = Marking,
            [SetPieceQuestion.Posts] = Posts,
            [SetPieceQuestion.DefensiveBalance] = DefensiveBalance
        };

        return all.Where(choice => choice.Value is not null).ToDictionary(choice => choice.Key, choice => choice.Value!);
    }
}
