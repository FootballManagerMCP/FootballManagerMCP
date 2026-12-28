using System.Net;
using System.Text;

namespace FootballManager.Tests;

/// <summary>A game that lists its one message blank for a number of reads, as it does just after processing.</summary>
public sealed class BusyInboxHandler(int blankReads) : HttpMessageHandler
{
    public int Reads { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.RequestUri!.Query.Contains("list=", StringComparison.Ordinal)
            ? $$"""{ "count": 1, "total": 1, "items": [ {{Message()}} ] }"""
            : """{ "values": { "NumberUnreadMessages": 1 } }""";

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
    }

    private string Message()
    {
        return ++Reads <= blankReads
            ? """{ "values": {}, "pending": [ "UniqueId", "NewsTitleString", "NewsBodyString" ] }"""
            : """{ "values": { "UniqueId": 3750, "NewsTitleString": "A bid", "NewsBodyString": "9.5M" } }""";
    }
}
