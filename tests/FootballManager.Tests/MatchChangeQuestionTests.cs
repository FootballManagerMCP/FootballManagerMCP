using McpServer;

namespace FootballManager.Tests;

public class MatchChangeQuestionTests
{
    [Fact]
    public void The_question_names_the_match_and_each_change()
    {
        const string plan = """
            { "opponent": "Barry Town", "clock": "63:12", "steps": [
              { "action": "Mentality", "from": "Balanced", "to": "Attacking", "status": "Planned" },
              { "action": "Team instruction", "subject": "Tempo", "from": "HigherTempo", "to": "HigherTempo", "status": "Unchanged" },
              { "action": "Substitution", "subject": "ST", "from": "Striker", "to": "Forward", "status": "Planned" } ],
              "notes": ["They can't be undone."] }
            """;

        Assert.Equal(
            """
            Football Manager: change your match against Barry Town (63:12)?

            - Mentality: Balanced → Attacking
            - Substitution (ST): Striker → Forward

            They can't be undone.
            """.ReplaceLineEndings("\n"),
            MatchChangeQuestion.From(plan));
    }
}
