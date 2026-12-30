using System.ComponentModel;
using System.Net.Http.Json;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public static class SetPieceOrdersTools
{
    private const string SetPieceDescription =
        "Corner, DirectFreeKick, WideFreeKick, DeepFreeKick, DefensiveThirdThrowIn, MiddleThirdThrowIn or AttackingThirdThrowIn.";

    [McpServerTool(Name = "get_set_piece_orders")]
    [Description("Get the orders behind one of the user's team's attacking set pieces from the running game, first " +
                 "choice first: its left-footed and right-footed takers, the groups of jobs ('jobGroups': the first group " +
                 "gets its players first when jobs are given out on matchday) with the players in each group's own order, and the penalty " +
                 "takers, which are the same for every set piece. takersBy and playersBy say who is in charge, the user or " +
                 "a member of staff. For the routines and who does what now, see get_set_pieces.")]
    public static async Task<string> GetSetPieceOrders(
        IHttpClientFactory httpFactory,
        [Description(SetPieceDescription)] string setPiece = "Corner",
        CancellationToken cancellationToken = default)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");
        var response = await http.GetAsync($"/api/v1/setpieceorders/{Uri.EscapeDataString(setPiece)}", cancellationToken);
        return await response.ReadContentOrError();
    }

    [McpServerTool(Name = "set_set_piece_orders")]
    [Description("Change the order of the takers or of the groups of jobs for one of the user's team's attacking set " +
                 "pieces, or the order of the penalty takers, in the running game (see get_set_piece_orders for the ids). " +
                 "List only who or what should come first: the rest follow as they were, and an order left out stays as it " +
                 "is. All the tactic slots share the set pieces. Players can't be added to an order, and the order of the " +
                 "players within a group of jobs can't be changed here. When a member of staff is in charge (takersBy, " +
                 "playersBy), they may change the order again: tell the user. By default this is a dry run: it returns " +
                 "the planned steps without changing anything. Show the user the plan, and only call again with " +
                 "apply=true once they have agreed. The first failed step stops the rest. Refused while a match is being " +
                 "played.")]
    public static async Task<string> SetSetPieceOrders(
        IHttpClientFactory httpFactory,
        [Description(SetPieceDescription)] string setPiece,
        [Description("FM ids of the left-footed takers to put first, in order.")]
        List<int>? leftFootedTakers = null,
        [Description("FM ids of the right-footed takers to put first, in order.")]
        List<int>? rightFootedTakers = null,
        [Description("Ids of the groups of jobs to put first, in order.")]
        List<int>? jobGroups = null,
        [Description("FM ids of the penalty takers to put first, in order.")]
        List<int>? penaltyTakers = null,
        [Description("False (the default) only checks and plans. True writes to the game: only once the user has " +
                     "agreed to the plan.")]
        bool apply = false,
        CancellationToken cancellationToken = default)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");

        var response = await http.PostAsJsonAsync(
            $"/api/v1/setpieceorders/{Uri.EscapeDataString(setPiece)}?apply={apply.ToString().ToLowerInvariant()}",
            new { leftFootedTakers, rightFootedTakers, jobGroups, penaltyTakers }, cancellationToken);

        return await response.ReadContentOrError();
    }
}
