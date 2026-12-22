using Kook.Rest;
using System;
using System.Threading.Tasks;
using System.Web;
using Xunit;

namespace Kook;

[Trait("Category", "Unit")]
public class InviteeTests
{
    [Theory]
    [InlineData("ABC123", "id")]
    [InlineData("https://kook.vip/example?a=x&b=y", "invite_url")]
    public async Task QueryPreservesFiltersAndCounts(string codeOrUrl, string parameter)
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        handler.Responses.Enqueue("""
            {"items":[{"show_name":"**D#0001","status":254,"joined_time":1773643290000,"active_time":0}],
             "meta":{"page":2,"page_total":2,"page_size":1,"total":2},"count":8,"keep_count":6,"loss_count":2}
            """);
        RestInviteePage page = await client.GetInviteesAsync(codeOrUrl, 3, properties =>
        {
            properties.Page = 2;
            properties.PageSize = 1;
            properties.Status = InviteeStatus.Left;
            properties.StartTime = new DateTime(2026, 3, 1);
            properties.EndTime = new DateTime(2026, 4, 1);
        });

        Uri uri = Assert.Single(handler.Requests);
        Assert.EndsWith("/invite/invitees", uri.AbsolutePath);
        var query = HttpUtility.ParseQueryString(uri.Query);
        Assert.Equal(codeOrUrl, query[parameter]);
        Assert.Equal("3", query["guild_id"]);
        Assert.Equal("2", query["page"]);
        Assert.Equal("1", query["page_size"]);
        Assert.Equal("254", query["status"]);
        Assert.Equal("2026-03-01 00:00:00", query["start_time"]);
        Assert.Equal("2026-04-01 00:00:00", query["end_time"]);
        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.Total);
        Assert.Equal(8, page.InviteeCount);
        Assert.Equal(6, page.RetainedCount);
        Assert.Equal(2, page.DepartedCount);
        RestInvitee user = Assert.Single(page.Invitees);
        Assert.Equal("**D#0001", user.DisplayName);
        Assert.Equal(InviteeStatus.Left, user.Status);
        Assert.Equal(1773643290000, user.JoinedAt.ToUnixTimeMilliseconds());
        Assert.Null(user.ActiveAt);
    }

    [Fact]
    public async Task InviteUsesItsCodeAndGuildId()
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        handler.Responses.Enqueue($$"""
            {"items":[{"id":12,"guild_id":"3","channel_id":"","guild_name":"G","url_code":"abc",
              "url":"https://example.com","user":{{ApiTestHandler.User}}}],"meta":{"page":1,"page_total":1} }
            """);
        handler.Responses.Enqueue("""{"items":[],"meta":{"page":1,"page_total":0},"count":0,"keep_count":0,"loss_count":0}""");
        var invite = Assert.IsType<RestInvite>(Assert.Single(await new RestGuild(client, 3).GetInvitesAsync()));
        Assert.Empty((await invite.GetInviteesAsync()).Invitees);
        Assert.Equal("?id=abc&page=1&page_size=50&guild_id=3", handler.Requests[1].Query);
    }

    [Fact]
    public async Task InvalidPaginationDoesNotSendRequest()
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.GetInviteesAsync("code", func: x => x.Page = 0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.GetInviteesAsync("code", func: x => x.PageSize = -1));
        Assert.Empty(handler.Requests);
    }
}
