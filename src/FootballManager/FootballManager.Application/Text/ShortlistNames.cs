using FluentResults;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.Scouting;

namespace FootballManager.Application.Text;

internal static class ShortlistNames
{
    public static Result<Shortlist> Resolve(IReadOnlyList<Shortlist> lists, string name, string parameter)
    {
        var exact = lists.Where(list => list.Name == name.Trim()).ToList();
        var normalised = GameNames.Normalise(name);
        var matches = exact.Count > 0
            ? exact
            : lists.Where(list => GameNames.Normalise(list.Name) == normalised).ToList();

        return matches.Count switch
        {
            1 => Result.Ok(matches[0]),
            0 => Result.Fail<Shortlist>(new ValidationError(parameter,
                [$"There's no shortlist called '{name}'. Use get_scouting to list the shortlists."])),
            _ => Result.Fail<Shortlist>(new ValidationError(parameter,
                [$"The shortlist '{name}' is ambiguous. Use a unique name as shown by get_scouting."]))
        };
    }
}
