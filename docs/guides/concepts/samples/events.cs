using Kook;
using Kook.WebSocket;

string? token = Environment.GetEnvironmentVariable("KookToken");
if (string.IsNullOrWhiteSpace(token))
    throw new InvalidOperationException("请设置环境变量 KookToken。");

using KookSocketClient client = new(new KookSocketConfig { MessageCacheSize = 100 });
client.MessageUpdated += MessageUpdatedAsync;
client.Ready += () =>
{
    Console.WriteLine("Bot 已就绪。");
    return Task.CompletedTask;
};

await client.LoginAsync(TokenType.Bot, token);
await client.StartAsync();
await Task.Delay(Timeout.Infinite);

static Task MessageUpdatedAsync(Cacheable<IMessage, Guid> before,
    Cacheable<IMessage, Guid> after, SocketTextChannel channel)
{
    // 未命中缓存时，无法从 API 恢复消息编辑前的内容。
    if (before.Value is { } oldMessage && after.Value is { } newMessage)
        Console.WriteLine($"消息 {after.Id} 的内容长度从 {oldMessage.Content.Length} 变为 {newMessage.Content.Length}。");
    else
        Console.WriteLine($"频道 {channel.Id} 中的消息 {after.Id} 已编辑，缓存中没有旧内容。");

    return Task.CompletedTask;
}
