using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.Continuing;
using FootballManager.Domain.Matches.Playing;

namespace FootballManager.Tests;

/// <summary>
/// A match that goes through the states the game's went through: the team's screen and its question, loading, the team
/// talk and the walk out, two halves with a break, the final whistle. A minute goes by at each look while it's played.
/// </summary>
public sealed class PlayableMatch : IMatchPlayGameClient, IContinueGameClient
{
    private static readonly string[] WalkOut = ["TeamTalk", "TunnelInterview", "StepOntoThePitch"];

    private readonly Dictionary<int, Action> _events = [];
    private bool _isOnScreen;
    private bool _isPlaying;
    private int _walkedOut;
    private int _loading;
    private int _looks;

    // The game stops answering from this look on; 0 for never.
    private int _silentFrom;
    private int _goalsFor;
    private int _goalsAgainst;
    private int _redCards;
    private int _injured;
    private bool _isHeld;

    public string? State { get; private set; } = "Tactics";
    public string Period { get; private set; } = "KickOff";
    public int Minute { get; private set; }
    public bool TakesTheTeam { get; init; } = true;

    public bool IsRunning => _isPlaying;
    public List<string> Pressed { get; } = [];

    public static PlayableMatch InPlay(int minute, string period = "FirstHalf", int silentFrom = 0)
    {
        return new PlayableMatch { _isOnScreen = true, State = "MatchLoading", Period = period, Minute = minute, _silentFrom = silentFrom };
    }

    public static PlayableMatch At(string state, string period = "KickOff", int minute = 0, bool onScreen = true)
    {
        return new PlayableMatch { _isOnScreen = onScreen, State = state, Period = period, Minute = minute };
    }

    public PlayableMatch WithGoalFor(int minute) => With(minute, () => _goalsFor++);
    public PlayableMatch WithGoalAgainst(int minute) => With(minute, () => _goalsAgainst++);
    public PlayableMatch WithRedCard(int minute) => With(minute, () => _redCards++);
    public PlayableMatch WithInjury(int minute) => With(minute, () => _injured++);

    // Hurt too badly to go on: the game stops and opens its tactics screen, and nothing plays until that's closed.
    public PlayableMatch WithReplacementNeeded(int minute) => With(minute, () =>
    {
        _isPlaying = false;
        _isHeld = true;
    });

    public PlayableMatch WithStoppage(int minute) => With(minute, () => _isPlaying = false);

    public Task<MatchStanding> GetStandingAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_silentFrom > 0 && ++_looks >= _silentFrom)
        {
            throw new GameRejectedException("The match is gone.");
        }

        Tick();

        return Task.FromResult(new MatchStanding
        {
            Stage = Stage(),
            Key = State,
            IsOnScreen = _isOnScreen,
            Clock = _isOnScreen ? $"{Minute:00}:00" : null,
            Period = _isOnScreen ? Period : null,
            GoalsFor = _isOnScreen ? _goalsFor : null,
            GoalsAgainst = _isOnScreen ? _goalsAgainst : null,
            RedCards = _isOnScreen ? _redCards : null,
            InjuredPlayers = _isOnScreen ? _injured : null,
            IsHeldForInjury = _isHeld
        });
    }

    public Task ConfirmTeamAsync(CancellationToken cancellationToken = default)
    {
        Pressed.Add("Confirm");

        if (TakesTheTeam)
        {
            State = "MatchLoading";
            _loading = 3;
        }

        return Task.CompletedTask;
    }

    public Task CloseTacticsScreenAsync(CancellationToken cancellationToken = default)
    {
        Pressed.Add("Close tactics");
        _isHeld = false;
        _isPlaying = true;
        return Task.CompletedTask;
    }

    public Task<bool> SetPlayingAsync(bool playing, CancellationToken cancellationToken = default)
    {
        Pressed.Add(playing ? "Play" : "Pause");
        _isPlaying = playing && !_isHeld;
        return Task.FromResult(_isPlaying);
    }

    public Task PressAsync(CancellationToken cancellationToken = default)
    {
        Pressed.Add(State!);

        switch (State)
        {
            case "Tactics":
                State = "SubmitTeam";
                break;
            case "TeamTalk" when Period == "KickOff" && _walkedOut < WalkOut.Length - 1:
            case "TunnelInterview":
                State = WalkOut[++_walkedOut];
                break;
            case "StepOntoThePitch":
                KickOff("FirstHalf");
                break;
            case "TeamTalk":
                State = "SecondHalf";
                break;
            case "SecondHalf":
                KickOff("SecondHalf");
                break;
            case "LeaveMatch":
                State = "CanContinue";
                _isOnScreen = false;
                break;
        }

        return Task.CompletedTask;
    }

    public Task<string?> GetSaveAsync(CancellationToken cancellationToken = default) => Task.FromResult<string?>("A save");

    public Task<ContinueState> GetStateAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task<bool> IsMatchOnScreenAsync(CancellationToken cancellationToken = default) => Task.FromResult(_isOnScreen);

    private PlayableMatch With(int minute, Action happens)
    {
        _events[minute] = happens;
        return this;
    }

    private void KickOff(string period)
    {
        State = "MatchLoading";
        Period = period;
        _isPlaying = true;
    }

    private void Tick()
    {
        if (_loading > 0 && --_loading == 0)
        {
            _isOnScreen = true;
            State = "TeamTalk";
        }

        if (!_isPlaying)
        {
            return;
        }

        Minute++;

        if (_events.Remove(Minute, out var happens))
        {
            happens();
        }

        if (Minute == 45 && Period == "FirstHalf")
        {
            End("HalfTime", "TeamTalk");
        }
        else if (Minute == 90)
        {
            End("FullTime", "LeaveMatch");
        }
    }

    private void End(string period, string state)
    {
        _isPlaying = false;
        Period = period;
        State = state;
    }

    private MatchStage Stage()
    {
        return _isPlaying ? MatchStage.Playing
            : State is "Tactics" or "SubmitTeam" ? MatchStage.TeamSelection
            : State == "MatchLoading" ? _isOnScreen ? MatchStage.Paused : MatchStage.Loading
            : !_isOnScreen ? MatchStage.None
            : State == "PenaltyTakers" ? MatchStage.GameScreen
            : Period == "FullTime" ? MatchStage.FullTime
            : MatchStage.Break;
    }
}
