using Kook.Rest;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Kook;

[Trait("Category", "Unit")]
public class ApiResponseTests
{
    [Fact]
    public async Task CurrentUserReadsSnakeCaseFields()
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        Assert.Equal("86", client.CurrentUser!.MobilePrefix);
        Assert.Equal("****", client.CurrentUser.Mobile);
        Assert.Equal(7, client.CurrentUser.InvitedCount);
    }

    [Theory]
    [InlineData(1, 1700000000000)]
    [InlineData(2, 0)]
    public async Task DirectMessageUsesAuthorAndEditTime(int authorId, long timestamp)
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        RestDMChannel channel = new(client, Guid.NewGuid(), 2);
        Guid id = Guid.NewGuid();
        handler.Responses.Enqueue($$"""
            {"id":"{{id}}","author_id":"{{authorId}}","type":9,"content":"ok","image_name":"",
             "embeds":[],"reactions":[],"updated_at":{{timestamp}}}
            """);
        RestMessage message = await channel.GetMessageAsync(id);
        Assert.Equal((ulong)authorId, message.Author.Id);
        Assert.Equal(timestamp == 0 ? null : DateTimeOffset.FromUnixTimeMilliseconds(timestamp), message.EditedTimestamp);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(99)]
    public void FriendStatePreservesUnknownValues(int status)
    {
        string json = $$"""{"relation_status":{{status}},"friend_info":{{ApiTestHandler.User}}}""";
        var friend = JsonSerializer.Deserialize<API.Rest.FriendState>(json, new JsonSerializerOptions
        {
            NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
        });
        Assert.Equal(status == 0 ? null : (IntimacyState?)status, friend!.IntimacyState);
        Assert.Equal(status, JsonSerializer.SerializeToElement(friend).GetProperty("relation_status").GetInt32());
    }

    [Theory]
    [InlineData("\"\"", 0)]
    [InlineData("null", 0)]
    [InlineData("\"456\"", 456)]
    [InlineData("456", 456)]
    public async Task InviteHandlesMissingChannel(string value, int channelId)
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        handler.Responses.Enqueue($$"""
            {"items":[{"id":12,"guild_id":"3","channel_id":{{value}},"guild_name":"G","url_code":"x",
              "url":"https://example.com","user":{{ApiTestHandler.User}}}],"meta":{"page":1,"page_total":1} }
            """);
        var invite = Assert.Single(await new RestGuild(client, 3).GetInvitesAsync());
        Assert.Equal(channelId == 0 ? null : (ulong?)channelId, invite.ChannelId);
    }

    private static readonly string FirstBanPage = $$"""
        {"items":[{"user_id":"1","created_time":1700000000000,"remark":"","user":{{ApiTestHandler.User}}}],
         "meta":{"page":1,"page_total":2,"page_size":1,"total":2} }
        """;

    [Fact]
    public async Task BansStopWhenTheSamePageIsReturnedTwice()
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        RestGuild guild = new(client, 3);
        handler.Responses.Enqueue(FirstBanPage);
        handler.Responses.Enqueue(FirstBanPage);
        Assert.Single(await guild.GetBansAsync());
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task BanLookupStopsAtMatchAndReturnsNullForMissingUser()
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        RestGuild guild = new(client, 3);
        handler.Responses.Enqueue(FirstBanPage);
        Assert.NotNull(await guild.GetBanAsync(1));
        Assert.Single(handler.Requests);
        handler.Responses.Enqueue("""{"items":[],"meta":{"page":1,"page_total":0}}""");
        Assert.Null(await guild.GetBanAsync(2));
    }

    [Fact]
    public async Task BansFollowPaginationAndFindMembersOnLaterPages()
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        RestGuild guild = new(client, 3);
        for (int pass = 0; pass < 2; pass++)
            for (int page = 1; page <= 2; page++)
            {
                string user = ApiTestHandler.User.Replace("\"1\"", $"\"{page}\"");
                handler.Responses.Enqueue($$"""
                    {"items":[{"user_id":"{{page}}","created_time":1700000000000,"remark":"","user":{{user}}}],
                     "meta":{"page":{{page}},"page_total":2,"page_size":1,"total":2} }
                    """);
            }
        Assert.Equal(new ulong[] { 1, 2 }, (await guild.GetBansAsync()).Select(x => x.User.Id));
        Assert.Contains("page=2", handler.Requests[1].Query);
        Assert.Equal(2UL, (await guild.GetBanAsync(2))!.User.Id);
        handler.Responses.Enqueue("""{"items":[],"meta":{"page":1,"page_total":0}}""");
        Assert.Empty(await guild.GetBansAsync());
    }
}
