namespace FootballManager.Domain.Matches;

/// <summary>
/// The tactic the user's match is being played with. The game copies the active slot into it at kick-off, and changes
/// made during the match go to this copy, never to the slot. Values are keys, the game's English identifiers as
/// set_tactic takes them; null is a value the game didn't answer.
/// </summary>
public class MatchTactic
{
    public string? Mentality { get; set; }
    public string? InPossessionFormation { get; set; }
    public string? OutOfPossessionFormation { get; set; }

    /// <summary>Each team instruction's option, by instruction.</summary>
    public Dictionary<string, string?> TeamInstructions { get; set; } = [];

    /// <summary>
    /// The players on the pitch, in lineup order: a substitute who has come on is among them. Null when the game left the
    /// lineup unanswered.
    /// </summary>
    public List<MatchTacticPlayer>? Players { get; set; } = [];

    /// <summary>
    /// This look with what the game left unanswered taken from <paramref name="before"/>: a busy game can leave a read
    /// pending, and that changes nothing.
    /// </summary>
    public MatchTactic WithGapsFrom(MatchTactic before)
    {
        var earlier = ById(before.Players ?? []);
        var instructions = new Dictionary<string, string?>(before.TeamInstructions);

        foreach (var (instruction, option) in TeamInstructions.Where(instruction => instruction.Value is not null))
        {
            instructions[instruction] = option;
        }

        return new MatchTactic
        {
            Mentality = Mentality ?? before.Mentality,
            InPossessionFormation = InPossessionFormation ?? before.InPossessionFormation,
            OutOfPossessionFormation = OutOfPossessionFormation ?? before.OutOfPossessionFormation,
            TeamInstructions = instructions,
            Players = Players?.Select(player => earlier.TryGetValue(player.PlayerId, out var was)
                ? new MatchTacticPlayer
                {
                    PlayerId = player.PlayerId,
                    Name = player.Name ?? was.Name,
                    Position = player.Position ?? was.Position,
                    Role = player.Role ?? was.Role,
                    OutOfPossessionPosition = player.OutOfPossessionPosition ?? was.OutOfPossessionPosition,
                    OutOfPossessionRole = player.OutOfPossessionRole ?? was.OutOfPossessionRole
                }
                : player).ToList() ?? before.Players
        };
    }

    /// <summary>
    /// What differs from <paramref name="before"/>, seen at <paramref name="clock"/>: the settings, the players who came
    /// on or went off, and the positions and roles of those on the pitch in both. A value unknown in either look isn't
    /// compared.
    /// </summary>
    public List<TacticalChange> ChangesFrom(MatchTactic before, string? clock, string? period)
    {
        var changes = new List<TacticalChange>();

        void Compare(TacticalSetting setting, string? from, string? to, string? instruction = null, MatchTacticPlayer? player = null)
        {
            if (from is null || to is null || from == to)
            {
                return;
            }

            changes.Add(new TacticalChange
            {
                Clock = clock,
                Period = period,
                Setting = setting,
                Instruction = instruction,
                PlayerId = player?.PlayerId,
                Player = player?.Name,
                From = from,
                To = to
            });
        }

        Compare(TacticalSetting.Mentality, before.Mentality, Mentality);
        Compare(TacticalSetting.InPossessionFormation, before.InPossessionFormation, InPossessionFormation);
        Compare(TacticalSetting.OutOfPossessionFormation, before.OutOfPossessionFormation, OutOfPossessionFormation);

        foreach (var (instruction, option) in TeamInstructions)
        {
            Compare(TacticalSetting.TeamInstruction, before.TeamInstructions.GetValueOrDefault(instruction), option, instruction);
        }

        if (before.Players is null || Players is null)
        {
            return changes;
        }

        var earlier = ById(before.Players);
        var now = ById(Players);

        foreach (var player in before.Players.Where(player => !now.ContainsKey(player.PlayerId)))
        {
            changes.Add(Moved(TacticalSetting.PlayerOff, player, from: player.Position, to: null));
        }

        foreach (var player in Players)
        {
            if (!earlier.TryGetValue(player.PlayerId, out var was))
            {
                changes.Add(Moved(TacticalSetting.PlayerOn, player, from: null, to: player.Position));
                continue;
            }

            Compare(TacticalSetting.InPossessionPosition, was.Position, player.Position, player: player);
            Compare(TacticalSetting.InPossessionRole, was.Role, player.Role, player: player);
            Compare(TacticalSetting.OutOfPossessionPosition, was.OutOfPossessionPosition, player.OutOfPossessionPosition, player: player);
            Compare(TacticalSetting.OutOfPossessionRole, was.OutOfPossessionRole, player.OutOfPossessionRole, player: player);
        }

        return changes;

        TacticalChange Moved(TacticalSetting setting, MatchTacticPlayer player, string? from, string? to)
        {
            return new TacticalChange
            {
                Clock = clock,
                Period = period,
                Setting = setting,
                PlayerId = player.PlayerId,
                Player = player.Name,
                From = from,
                To = to
            };
        }
    }

    private static Dictionary<int, MatchTacticPlayer> ById(IEnumerable<MatchTacticPlayer> players)
    {
        return players.DistinctBy(player => player.PlayerId).ToDictionary(player => player.PlayerId);
    }
}
