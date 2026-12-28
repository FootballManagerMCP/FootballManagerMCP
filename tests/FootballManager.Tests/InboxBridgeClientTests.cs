using FootballManager.Application.Exceptions;
using FootballManager.Infrastructure.Clients;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FootballManager.Tests;

public class InboxBridgeClientTests
{
    [Fact]
    public async Task A_message_listed_before_its_contents_is_read_again()
    {
        var game = new BusyInboxHandler(blankReads: 2);

        var inbox = await Client(game).GetInboxAsync(unreadOnly: true, 0, 20, false);

        var message = Assert.Single(inbox.Messages);
        Assert.Equal((3750, "A bid", "9.5M"), (message.Id, message.Title, message.Body));
        Assert.Equal(3, game.Reads);
    }

    [Fact]
    public async Task A_message_that_stays_blank_is_never_passed_on()
    {
        await Assert.ThrowsAsync<GameUnavailableException>(
            () => Client(new BusyInboxHandler(blankReads: int.MaxValue)).GetInboxAsync(unreadOnly: true, 0, 20, false));
    }

    private static InboxBridgeClient Client(HttpMessageHandler game)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName)
            .Returns(_ => new HttpClient(game, disposeHandler: false) { BaseAddress = new Uri("http://localhost:5121") });

        var bridge = new GameBridge(factory, NullLogger<GameBridge>.Instance);
        return new InboxBridgeClient(bridge, new GameVocabulary(bridge));
    }
}
