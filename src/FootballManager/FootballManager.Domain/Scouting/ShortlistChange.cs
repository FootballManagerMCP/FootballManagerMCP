namespace FootballManager.Domain.Scouting;

public class ShortlistChange
{
    public required string Name { get; set; }
    public bool Applied { get; set; }
    public List<Shortlist> Shortlists { get; set; } = [];
}
