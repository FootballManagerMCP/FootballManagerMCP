using FootballManager.Application.Exceptions;
using FootballManager.Domain.Staff;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos.Staff;
using Mapster;

namespace FootballManager.Infrastructure.Clients;

internal static class StaffSearchRows
{
    // Staff ratings are option records. The bare player attribute properties can stay pending forever.
    internal static readonly Dictionary<string, string> Paths = Enum.GetValues<StaffSearchAttribute>()
        .ToDictionary(key => (key switch
        {
            StaffSearchAttribute.Fitness => StaffConstants.Fitness,
            StaffSearchAttribute.Goalkeeping => StaffConstants.Goalkeeping,
            StaffSearchAttribute.WorkingWithYoungsters => StaffConstants.WorkingWithYoungsters,
            _ => key.ToString()
        }) + "Attribute.PropertyValue", key => key.ToString());

    private static readonly string[] Fields =
    [
        GameConstants.UniqueId, GameConstants.Name, GameConstants.Age, StaffConstants.Nationality, StaffConstants.Job,
        "Club.Name", CompetitionConstants.Wage, CompetitionConstants.ContractEndDate,
        CompetitionConstants.ContractHasEndDate, "CanViewNonPlayerAttributes",
        .. Paths.Keys
    ];

    public static async Task<List<StaffCandidate>> ReadAsync(
        GameBridge bridge, int offset, int count, int available, CancellationToken cancellationToken)
    {
        var query = BridgeQuery.FromHuman().Context(ScoutingConstants.SearchType, StaffInterestBridgeClient.StaffSearch)
            .WithHumanAndTeam().List(ScoutingConstants.PersonSearch).Skip(offset).Take(count).Props(Fields);

        for (var attempt = 0; attempt < 3; attempt++)
        {
            var page = await bridge.GetListAsync<BridgeStaffCandidateDto>(query, cancellationToken, gapsExpected: true);
            if (page.Total != available)
            {
                throw new GameUnavailableException("The staff results changed while reading. Run the search again.");
            }

            // Unemployed people have no Club.Name. Only retry incomplete identities or pending visible ratings.
            if (page.Items.Count == count && page.Items.All(row => row.Values.Id is > 0 && row.Values.Name != null &&
                row.Values.CanViewNonPlayerAttributes.HasValue &&
                (row.Values.CanViewNonPlayerAttributes == false || row.Pending?.Any(Paths.ContainsKey) != true)))
            {
                return page.Items.Select(row => row.Values.Adapt<StaffCandidate>()).ToList();
            }
        }

        throw new GameUnavailableException($"FM did not finish loading staff at offset {offset}.");
    }
}
