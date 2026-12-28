using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.SetPieces;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace FootballManager.Tests;

public class SetPiecesServiceTests
{
    private readonly ISetPiecesGameClient _game = Substitute.For<ISetPiecesGameClient>();

    public SetPiecesServiceTests()
    {
        _game.Answers.Returns(Enum.GetValues<SetPieceQuestion>().ToDictionary(question => question, _ => new List<string> { "One", "Two" }));
        _game.RunWizardAsync(default!).ReturnsForAnyArgs([new SetPieceAnswer { Question = SetPieceQuestion.Marking, Answer = "One" }]);
        _game.GetSetPiecesAsync().ReturnsForAnyArgs(new TeamSetPieces { HaveBeenCreated = true });
    }

    [Fact]
    public async Task A_dry_run_says_what_it_would_answer_and_changes_nothing()
    {
        var result = await new SetPiecesService(_game).SetSetPiecesAsync(new SetPieceChoices { Marking = "Two" }, apply: false);

        Assert.False(result.Value.Applied);
        var answer = Assert.Single(result.Value.Answers);
        Assert.Equal((SetPieceQuestion.Marking, "Two"), (answer.Question, answer.Answer));
        Assert.Equal(5, result.Value.LeftToStaff.Count);
        Assert.DoesNotContain(SetPieceQuestion.Marking, result.Value.LeftToStaff);
        await _game.DidNotReceiveWithAnyArgs().RunWizardAsync(default!);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_unknown_answer_is_refused_with_the_ones_there_are(bool apply)
    {
        var result = await new SetPiecesService(_game).SetSetPiecesAsync(new SetPieceChoices { Posts = "Three", Cross = "One" }, apply);

        var error = Assert.IsType<ValidationError>(Assert.Single(result.Errors));
        Assert.Equal("Posts", error.PropertyName);
        Assert.Contains("One, Two", Assert.Single(error.ErrorMessages));
        await _game.DidNotReceiveWithAnyArgs().RunWizardAsync(default!);
    }

    [Fact]
    public async Task Applying_gives_the_answers_and_the_new_set_pieces()
    {
        var result = await new SetPiecesService(_game).SetSetPiecesAsync(new SetPieceChoices(), apply: true);

        Assert.True(result.Value.Applied);
        Assert.Single(result.Value.Answers);
        Assert.True(result.Value.SetPieces!.HaveBeenCreated);
    }

    [Fact]
    public async Task A_game_too_busy_to_read_them_back_doesnt_hide_the_change()
    {
        _game.GetSetPiecesAsync().ThrowsAsyncForAnyArgs(new GameUnavailableException("Busy."));

        var result = await new SetPiecesService(_game).SetSetPiecesAsync(new SetPieceChoices(), apply: true);

        Assert.True(result.Value.Applied);
        Assert.Null(result.Value.SetPieces);
    }

    [Fact]
    public async Task What_the_game_refuses_is_passed_on()
    {
        _game.RunWizardAsync(default!).ThrowsAsyncForAnyArgs(new GameRejectedException("No full tactic."));

        var result = await new SetPiecesService(_game).SetSetPiecesAsync(new SetPieceChoices(), apply: true);

        Assert.Equal("No full tactic.", Assert.Single(Assert.IsType<ValidationError>(Assert.Single(result.Errors)).ErrorMessages));
    }
}
