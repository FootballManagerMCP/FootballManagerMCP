using System.ComponentModel;
using System.Net.Http.Json;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public static class OppositionInstructionsTools
{
    [McpServerTool(Name = "get_opposition_instructions")]
    [Description("Get the user's opposition instructions for the next match from the running game: tight marking, " +
                 "trigger press, tackling and which foot to show onto. 'players' are the eleven the game expects the " +
                 "opponent to start, each with the instructions set for him; 'positions' are the instructions set per " +
                 "position. An instruction that isn't set is left out. A player with usesOwnInstructions true follows " +
                 "only his own, so with none set nothing applies to him, whatever his position has; false, and he " +
                 "follows his position's. 'players' is empty when there's no next match.")]
    public static async Task<string> GetOppositionInstructions(
        IHttpClientFactory httpFactory, CancellationToken cancellationToken = default)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");
        var response = await http.GetAsync("/api/v1/oppositioninstructions", cancellationToken);
        return await response.ReadContentOrError();
    }

    [McpServerTool(Name = "set_opposition_instructions")]
    [Description("Set opposition instructions for single players of the next opponent, in the running game (see " +
                 "get_opposition_instructions). The instructions per position, and those of players not named, stay as " +
                 "they are. By default this is a dry run: it checks the players and keys and returns the planned steps " +
                 "without changing anything. Show the user the plan, and only call again with apply=true once they have " +
                 "agreed. The first failed step stops the rest, and the answer reports each step as Done, Failed or " +
                 "Skipped, or Unchanged when it's already so. Only the expected eleven can be named. A player who " +
                 "follows his position's instructions is refused: the user switches him to his own on the game's " +
                 "opposition instructions screen. Refused while a match is being played.")]
    public static async Task<string> SetOppositionInstructions(
        IHttpClientFactory httpFactory,
        [Description("The opponents to give instructions for, each once.")]
        List<OppositionPlayerEntry> players,
        [Description("False (the default) only checks and plans. True writes to the game: only once the user has " +
                     "agreed to the plan.")]
        bool apply = false,
        CancellationToken cancellationToken = default)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");

        var response = await http.PostAsJsonAsync(
            $"/api/v1/oppositioninstructions?apply={apply.ToString().ToLowerInvariant()}", new { players }, cancellationToken);

        return await response.ReadContentOrError();
    }
}
