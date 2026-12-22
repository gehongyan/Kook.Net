using Kook.API.Rest;
using Kook.Rest;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Kook;

[Trait("Category", "Unit")]
public class ApiRequestTests
{
    [Fact]
    public async Task MemberFiltersAreOptionalAndSentAsQueryParameters()
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        RestGuild guild = new(client, 123);
        const string empty = """{"items":[],"meta":{"page":1,"page_total":0}}""";
        handler.Responses.Enqueue(empty);
        handler.Responses.Enqueue(empty);
        await guild.SearchUsersAsync(_ => { }).FlattenAsync();
        await guild.SearchUsersAsync(x =>
        {
            x.ChannelId = 456;
            x.UserId = 789;
        }).FlattenAsync();
        Assert.DoesNotContain("channel_id", handler.Requests[0].Query);
        Assert.DoesNotContain("filter_user_id", handler.Requests[0].Query);
        Assert.Contains("&channel_id=456", handler.Requests[1].Query);
        Assert.Contains("&filter_user_id=789", handler.Requests[1].Query);
    }

    [Fact]
    public async Task MuteAndDeafenUseStringUserId()
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        RestGuildUser member = new(client, new RestGuild(client, 123), 456);
        for (int i = 0; i < 4; i++)
            handler.Responses.Enqueue("{}");
        await member.MuteAsync();
        await member.DeafenAsync();
        await member.UnmuteAsync();
        await member.UndeafenAsync();

        for (int i = 0; i < 4; i++)
        {
            Assert.EndsWith(i < 2 ? "/guild-mute/create" : "/guild-mute/delete", handler.Requests[i].AbsolutePath);
            JsonElement body = JsonSerializer.Deserialize<JsonElement>(handler.Bodies[i]);
            Assert.Equal("123", body.GetProperty("guild_id").GetString());
            Assert.Equal("456", body.GetProperty("user_id").GetString());
            Assert.False(body.TryGetProperty("target_id", out _));
            Assert.Equal(i % 2 + 1, body.GetProperty("type").GetInt32());
        }
    }

    [Fact]
    public void FriendRequestOmitsAbsentGuildAndWritesStringId()
    {
        RequestFriendParams args = new() { FullQualification = "Bot#0001", Source = RequestFriendSource.FullQualification };
        Assert.False(JsonSerializer.SerializeToElement(args).TryGetProperty("guild_id", out _));
        args.GuildId = 123;
        args.Source = RequestFriendSource.Guild;
        Assert.Equal("123", JsonSerializer.SerializeToElement(args).GetProperty("guild_id").GetString());
    }

    [Fact]
    public void EmoteMultipartUsesTextGuildId()
    {
        using MemoryStream stream = new();
        CreateGuildEmoteParams args = new() { GuildId = 123, File = stream };
        Assert.Equal("123", args.ToDictionary()["guild_id"]);
    }

    [Fact]
    public async Task IntimacyUpdateReadsRequestedUserFirst()
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        handler.Responses.Enqueue("""{"img_url":"","social_info":"ok","score":8,"img_list":[]}""");
        handler.Responses.Enqueue("{}");
        await new RestUser(client, 2).UpdateIntimacyAsync(x => x.Score = 9);
        Assert.Equal("?user_id=2", handler.Requests[0].Query);
        Assert.EndsWith("/intimacy/update", handler.Requests[1].AbsolutePath);
        Assert.Equal(9, JsonSerializer.Deserialize<JsonElement>(handler.Bodies[1]).GetProperty("score").GetInt32());
    }

    [Fact]
    public async Task PermissionOverwritesUseGet()
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        handler.Responses.Enqueue("""{"permission_overwrites":[],"permission_users":[]}""");
        await client.ApiClient.GetChannelPermissionOverwritesAsync(23);
        Assert.Equal(HttpMethod.Get, Assert.Single(handler.Methods));
        Assert.Equal("?channel_id=23", Assert.Single(handler.Requests).Query);
    }
}
