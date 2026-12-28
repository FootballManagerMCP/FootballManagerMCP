using System.Net;
using System.Text;
using System.Web;

namespace FootballManager.Tests;

/// <summary>
/// A game with an attacking corner that has a taker per side, a throw-in layout and a defended corner; no other set
/// piece has a routine. Its texts are French, as in a French game.
/// </summary>
public sealed class SetPiecesHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var query = HttpUtility.ParseQueryString(request.RequestUri!.Query);
        var contexts = query.GetValues("ctx") ?? [];

        var body = request.RequestUri.AbsolutePath == "/squad" ? Squad
            : query["props"] != "CurrentSetPieceRoutine" ? Summary
            : (Of("SetPieceType"), Of("SetPieceScenario"), Of("SetPiecePitchSide")) switch
            {
                ("0", "1", "0") => Corner(taker: 1, lurker: 2),
                ("0", "1", "1") => Corner(taker: 2, lurker: 1),
                ("0", "2", _) => DefendedCorner,
                ("6", "1", _) => ThrowIn,
                _ => NoRoutine
            };

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });

        string? Of(string context)
        {
            return contexts.FirstOrDefault(c => c.StartsWith(context + ":", StringComparison.Ordinal))?.Split(':')[1];
        }
    }

    private const string Squad = """
        { "items": [
            { "source": { "$ref": "Person", "index": 1 }, "values": { "Name": "Right Foot" } },
            { "source": { "$ref": "Person", "index": 2 }, "values": { "Name": "Left Foot" } },
            { "source": { "$ref": "Person", "index": 3 }, "values": { "Name": "Tall One" } }
        ] }
        """;

    private const string Summary = """
        { "values": {
            "SetPiecesHaveBeenCreated": true,
            "SetPieceResponsibilites.SetPieceTacticResponsibilityPerson.Name": "The Manager",
            "SetPieceResponsibilites.SetPiecePersonnelResponsibilityPerson.Name": "The Assistant",
            "SetPieceResponsibilites.SetPieceTakersResponsibilityPerson.Name": "",
            "SetPiecePenaltyTakersList": [
                { "Index": 1, "player": { "$ref": "Person", "index": 1 } },
                { "Index": 0, "player": { "$ref": "Person", "index": 2 } }
            ]
        } }
        """;

    private const string DefendedCorner = """
        { "values": { "CurrentSetPieceRoutine": {
            "SetPieceRoutineCount": 1,
            "SetPieceTaker": { "$type": "SI.Bindable.NullReference" },
            "SetPieceStrategyDropdownValue": { "DisplayValue": "", "PropertyValue": {} },
            "SetPieceDeliveryType": 2,
            "DeliveryTypeDropdown": [],
            "InTheBoxList": [ { "SetPieceCategoryInstructionList": [
                { "Name": "a1", "player": { "$ref": "Person", "index": 9 }, "SetPieceInstruction": { "DisplayValue": "Marquage de zone" } }
            ] } ]
        } } }
        """;

    // The layout's players are listed where the other routines have their groups of jobs.
    private const string ThrowIn = """
        { "values": { "CurrentSetPieceRoutine": {
            "SetPieceRoutineCount": 2,
            "SetPieceTaker": { "$ref": "Person", "index": 3 },
            "UseThrowInLayout": true,
            "RoutinePresetName": "Conserver le ballon",
            "InTheBoxList": [
                { "Index": 0, "Name": "a1", "player": { "$ref": "Person", "index": 1 }, "SetPieceInstruction": { "DisplayValue": "", "PropertyValue": {} } }
            ]
        } } }
        """;

    private const string NoRoutine = """{ "values": { "CurrentSetPieceRoutine": { "SetPieceRoutineCount": 0, "SetPieceType": -1 } } }""";

    private static string Corner(int taker, int lurker)
    {
        return $$"""
            { "values": { "CurrentSetPieceRoutine": {
                "SetPieceRoutineCount": 1,
                "SetPieceTaker": { "$ref": "Person", "index": {{taker}} },
                "SetPieceStrategy": 2,
                "SetPieceStrategyDropdownValue": { "DisplayValue": "Premier poteau", "PropertyValue": 2 },
                "SetPieceDeliveryType": 0,
                "DeliveryTypeDropdown": [
                    { "DisplayValue": "Corner rentrant", "PropertyValue": 0 }, { "DisplayValue": "Corner sortant", "PropertyValue": 1 }
                ],
                "UseThrowInLayout": false,
                "RoutinePresetName": "Combinaison par défaut",
                "InTheBoxList": [ { "SetPieceCategoryInstructionList": [
                    { "Name": "a1", "player": { "$ref": "Person", "index": 3 }, "SetPieceInstruction": { "DisplayValue": "Attaquer", "PropertyValue": { "Index": 0 } } },
                    { "Name": "a2", "player": { "$type": "SI.Bindable.NullReference" }, "SetPieceInstruction": { "DisplayValue": "Attaquer" } }
                ] } ],
                "OutTheBoxList": [ { "SetPieceCategoryInstructionList": [
                    { "Name": "c1", "player": { "$ref": "Person", "index": {{lurker}} }, "SetPieceInstruction": { "DisplayValue": "Rôder" } }
                ] } ]
            } } }
            """;
    }
}
