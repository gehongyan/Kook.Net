using Kook.Rest;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Kook;

[Trait("Category", "Unit")]
public class ThreadApiTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ThreadPagesDeduplicateBoundaryAndStopWhenCursorStalls(bool stalled)
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        RestThreadChannel channel = new(client, new RestGuild(client, 3), 5);
        const int size = KookConfig.MaxThreadsPerBatch;
        string Page(int start) => JsonSerializer.Serialize(new
        {
            items = Enumerable.Range(start, stalled ? size : size + 1).Select(id => new
            {
                id, create_time = 1700000000000L - id, title = "Title", medias = new object[0],
                preview_content = "Preview", user = JsonSerializer.Deserialize<JsonElement>(ApiTestHandler.User),
                tags = new object[0]
            })
        });
        handler.Responses.Enqueue(Page(1));
        handler.Responses.Enqueue(Page(stalled ? 1 : size));
        var result = await channel.GetThreadsAsync(System.DateTimeOffset.FromUnixTimeMilliseconds(1700000000000L),
            ThreadSortOrder.CreationTime, size + 1).FlattenAsync();
        Assert.Equal(Enumerable.Range(1, stalled ? size : size + 1).Select(id => (ulong)id), result.Select(thread => thread.Id));
        Assert.Equal(2, handler.Requests.Count);
        Assert.Contains($"&time={1700000000000L - size}", handler.Requests[1].Query);
    }

    [Fact]
    public async Task CreateThreadChannelSendsThreadType()
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        handler.Responses.Enqueue("""{"id":"5","name":"Forum","type":4,"permission_overwrites":[],"permission_users":[]}""");
        await new RestGuild(client, 3).CreateThreadChannelAsync("Forum");
        Assert.Equal(4, JsonSerializer.Deserialize<JsonElement>(Assert.Single(handler.Bodies)).GetProperty("type").GetInt32());
    }

    [Theory]
    [InlineData(SortMode.Ascending, "asc")]
    [InlineData(SortMode.Descending, "desc")]
    public async Task ReplyQueryUsesSingleDelimiterAndStringOrder(SortMode sort, string order)
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        handler.Responses.Enqueue("""{"items":[],"meta":{"page":1,"page_total":1}}""");
        await client.ApiClient.QueryThreadPostsAsync(5, 11, postId: 12, limit: 3, sorting: sort).FlattenAsync();
        Assert.Equal($"?channel_id=5&thread_id=11&order={order}&post_id=12&page_size=3&page=1", Assert.Single(handler.Requests).Query);
    }

    [Fact]
    public async Task ThreadQueryFiltersCategoryAndLimitsOversizedPage()
    {
        using ApiTestHandler handler = new();
        using KookRestClient client = await handler.LoginAsync();
        RestThreadChannel channel = new(client, new RestGuild(client, 3), 5);
        RestThreadCategory category = new(client, channel, 23);
        var threads = Enumerable.Range(1, 3).Select(id => new
        {
            id, title = "Title", medias = new object[0], preview_content = "Preview",
            user = JsonSerializer.Deserialize<JsonElement>(ApiTestHandler.User), tags = new object[0]
        });
        handler.Responses.Enqueue(JsonSerializer.Serialize(new { items = threads }));
        var result = await channel.GetThreadsAsync(2, category).FlattenAsync();
        Assert.Contains("&category_id=23", Assert.Single(handler.Requests).Query);
        Assert.Equal(new ulong[] { 1, 2 }, result.Select(thread => thread.Id));
    }
}
