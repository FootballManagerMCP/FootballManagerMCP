using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Web;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Tests;

/// <summary>
/// A game whose set piece wizard works as the real one does: a question at a time in the game's order, Back to answer
/// again, and routines that only change once it's completed. Keeps the events sent, in order.
/// </summary>
public sealed partial class SetPieceWizardHandler(
    int question = 1, bool started = false, bool hasFullTactic = true, bool completes = true, bool recommends = true) : HttpMessageHandler
{
    // The staff's recommendation is the last answer of each question.
    private static readonly int[][] Questions = [[40, 41, 42], [60, 61], [50, 51, 52], [10, 11, 12], [20, 21, 22], [30, 31, 32]];

    private readonly int[] _answers = new int[Questions.Length];
    private int _question = question;
    private bool _started = started;

    // The attacking corner before the wizard: near post, inswinging.
    private (int Strategy, int Delivery) _corner = (2, 0);

    public List<string> Events { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var query = HttpUtility.ParseQueryString(request.RequestUri!.Query);

        if (request.RequestUri.AbsolutePath == "/native")
        {
            Press(query["event"]!, query["field"]);
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(new { values = Values() }), Encoding.UTF8, "application/json")
        });
    }

    private void Press(string wizardEvent, string? data)
    {
        switch (wizardEvent)
        {
            case SetPieceConstants.StartEvent:
                Events.Add("Start");
                _started = true;
                break;
            case SetPieceConstants.BackEvent:
                Events.Add("Back");
                _question--;
                break;
            case SetPieceConstants.AnswerEvent:
                var answer = int.Parse(AnswerId().Match(data!).Groups[1].Value);
                Events.Add(answer.ToString());
                _answers[_question - 1] = answer;
                _question = Math.Min(_question + 1, Questions.Length);
                break;
            case SetPieceConstants.CompleteEvent:
                Events.Add("Complete");

                if (completes)
                {
                    _corner = (SetPieceConstants.CornerValues[_answers[0]], SetPieceConstants.CornerValues[_answers[1]]);
                }

                break;
        }
    }

    private Dictionary<string, object> Values()
    {
        return new Dictionary<string, object>
        {
            [SetPieceConstants.HasStarted] = _started,
            [SetPieceConstants.HasFullTactic] = hasFullTactic,
            [SetPieceConstants.Question] = _question,
            [SetPieceConstants.IsLastQuestion] = _question == Questions.Length,
            [SetPieceConstants.AnswerList] = Questions[_question - 1].Select((id, index) => new
            {
                Index = index,
                AnswerID = id,
                IsStaffPreference = recommends && index == Questions[_question - 1].Length - 1
            }),
            [SetPieceConstants.Routine] = new { SetPieceStrategy = _corner.Strategy, SetPieceDeliveryType = _corner.Delivery }
        };
    }

    [GeneratedRegex(@"\[AnswerID=(\d+)\]")]
    private static partial Regex AnswerId();
}
