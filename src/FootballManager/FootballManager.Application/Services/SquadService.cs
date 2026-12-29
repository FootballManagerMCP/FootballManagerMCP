using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.Players;

namespace FootballManager.Application.Services;

public interface ISquadService
{
    Task<Result<Squad>> GetSquadAsync(
        bool includeAttributes = false,
        bool includeHidden = false,
        bool includeStats = false,
        bool includeContract = false,
        int? teamId = null,
        CancellationToken cancellationToken = default);
}

public class SquadService(ISquadGameClient gameClient) : ISquadService
{
    public async Task<Result<Squad>> GetSquadAsync(
        bool includeAttributes = false,
        bool includeHidden = false,
        bool includeStats = false,
        bool includeContract = false,
        int? teamId = null,
        CancellationToken cancellationToken = default)
    {
        // Hidden values are never fetched unless asked for, so they can't leak into an answer by accident.
        var attributes = new List<AttributeDefinition>();

        if (includeAttributes)
        {
            attributes.AddRange(PlayerAttributes.Visible);
        }

        if (includeHidden)
        {
            attributes.AddRange(PlayerAttributes.Hidden);
        }

        Squad squad;

        try
        {
            var teams = await gameClient.GetClubTeamsAsync(cancellationToken);
            var team = teams.FirstOrDefault(candidate => candidate.Id == teamId);

            if (teamId is not null && team is null)
            {
                return Result.Fail<Squad>(new ValidationError(
                    nameof(teamId),
                    [$"The club has no team {teamId}. Its teams: {string.Join(", ", teams.Select(known => $"{known.Id} {known.Name}"))}."]));
            }

            squad = await gameClient.GetSquadAsync(attributes, includeHidden, includeStats, includeContract, team, cancellationToken);
            squad.ClubTeams = teams;
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<Squad>(new GameUnavailableError(exception.Message));
        }

        squad.HiddenDataMasked = includeHidden && !squad.Players.Any(p => p.HasHiddenValues);
        return Result.Ok(squad);
    }
}
