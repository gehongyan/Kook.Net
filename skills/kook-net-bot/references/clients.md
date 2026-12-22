# 接入与生命周期

## 从需求选客户端

| 需求 | 入口 | 安装建议 |
| --- | --- | --- |
| 常驻进程收消息、命令、按钮和成员事件 | `Kook.WebSocket.KookSocketClient` | 新项目可直接装 `Kook.Net`，精简时用 `Kook.Net.WebSocket` |
| 定时通知、后台管理、只发请求 | `Kook.Rest.KookRestClient` | `Kook.Net.Rest`。已有网关时用其 `client.Rest` |
| 由公网 HTTP 端点接收 KOOK 网关事件 | `Kook.Webhook.AspNet.KookAspNetWebhookClient` | 另装 `Kook.Net.Webhook.AspNet`，自管监听器可选 `Kook.Net.Webhook.HttpListener` |
| 只有用于向指定目标推送的管道 URL 或访问令牌 | `Kook.Pipe.KookPipeClient` | `Kook.Net.Pipe` |
| .NET 通用主机负责启停 | `AddHostedKookSocketClient` 等 | 另装 `Kook.Net.Hosting`。只需要注册服务时用 `Kook.Net.DependencyInjection.Microsoft` |

`Kook.Net` 0.11.5 主包引用 Core、Rest、WebSocket、Webhook、Commands、Pipe。需要具体 Webhook 实现、XML 卡片、宿主或其它消息队列时，再选对应扩展包。直接引用多个 Kook.Net 包时统一版本，检查各包支持的目标框架。遇到实验性功能，先核对公开 API 是否已支持，再说明实验包的限制与变动风险。

## 新项目跑通第一条消息

以下在空目录创建 .NET 10 示例，使用普通 NuGet 版本管理。已有项目按其 SDK、项目文件和集中包版本约定调整。

```shell
dotnet new console -n PingBot -f net10.0
dotnet add PingBot/PingBot.csproj package Kook.Net --version 0.11.5
```

将 [Program.cs 模板](../assets/Program.cs.txt) 的内容写入刚生成的 `PingBot/Program.cs`，然后运行 `dotnet build PingBot/PingBot.csproj`。模板使用控制台项目默认的隐式 using。文件保留 `.txt` 后缀，避免 Skill 放入现有 .NET 项目时混入编译。

获得在线测试授权后，按 [从零开始](https://kooknet.dev/guides/getting_started/first-bot.html) 确认 Bot 连接模式为 WebSocket，已通过机器人邀请链接进入测试服务器，能查看目标文字频道并发送消息。由运行环境提供 `KOOK_BOT_TOKEN`，传给 `LoginAsync(TokenType.Bot, token)` 的是原始令牌值，不要拼接 HTTP 认证头。执行 `dotnet run --project PingBot --no-build`，等就绪后由普通用户在该频道发送 `!ping`，应只收到一条 `pong`。私聊和其它文字应静默，Ctrl+C 后应退出。

## WebSocket 的启动边界

1. 用 `using KookSocketClient client = new(config);` 持有长生命周期实例。0.11.5 的客户端实现 `IDisposable`。在登录前订阅 `Log`，在启动前挂好业务事件并完成模块加载。
2. `LoginAsync` 设置登录状态，`StartAsync` 启动连接流程。注册 `Connected`、`Disconnected`、`Ready` 观察不同阶段。控制台需保持进程存活，关闭时等待 `StopAsync` 并释放实例。切换登录身份前处理旧会话。
3. SDK 管理断线重连。恢复原会话与全新初始化的事件序列可能不同，不要在 `Disconnected` 中另起登录循环，也不要在 `Ready` 中反复绑定处理器。首次初始化、定时任务和欢迎公告分别实现幂等。

### Ready 后能读到什么

`KookSocketConfig.StartupCacheFetchMode` 决定服务器基础数据的下载时机。默认 `Auto` 根据服务器数量和两个阈值选模式，以下为 0.11.5 的默认阈值。

| 模式 | 默认自动选择条件 | 处理方式 |
| --- | --- | --- |
| `Synchronous` | 少于 5 个 | 等待基础数据下载任务再触发 Ready。大量服务器同步加载会拖慢连接 |
| `Asynchronous` | 5 到 49 个 | 启动后台下载后即可 Ready。涉及具体服务器时检查 `IsAvailable` |
| `Lazy` | 至少 50 个 | 按事件需要获取基础数据。主动任务不能假定所有频道已有缓存 |

基础数据包括服务器、频道、角色等。完整成员、语音状态和助力订阅还有各自的下载选项。只操作一个服务器时优先按需查询，参见 [实体与权限](entities.md)。

## 使用已有 .NET 主机

下例适用于引用 `Kook.Net.Hosting` 的 Generic Host 项目，需已有 `Microsoft.Extensions.Hosting` 实现。示例是独立的 `Program.cs`。宿主构建后、运行前可解析同一个客户端并订阅事件。若业务处理器由容器创建，确保它确实被解析并完成订阅。

```csharp
using Kook;
using Kook.Net.Hosting;
using Kook.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);
string? token = builder.Configuration["KOOK_BOT_TOKEN"];
if (string.IsNullOrWhiteSpace(token))
    throw new InvalidOperationException("请设置 KOOK_BOT_TOKEN。");

builder.Services.AddHostedKookSocketClient(
    config => config.MessageCacheSize = 50, TokenType.Bot, token);

using IHost host = builder.Build();
var client = host.Services.GetRequiredService<KookSocketClient>();
client.MessageReceived += async (message, author, channel) =>
{
    if (channel.Type == ChannelType.Text
        && message is SocketUserMessage { Source: MessageSource.User, Content: "!ping" }
        && author.Id != client.CurrentUser?.Id)
        await channel.SendTextAsync("pong");
};
await host.RunAsync();
```

- `AddHostedKookSocketClient` 由宿主登录、启动、停止和登出。业务服务只订阅、退订，避免同时在后台服务里手动启停。单独用 `AddKookSocketClient` 则需要项目自己管理运行周期。
- 在长生命周期处理器内按工作单元创建 DI 作用域。不要在单例构造时捕获作用域内的数据库上下文。异步命令需要特别处理作用域寿命，见 [文本命令](commands.md)。

## ASP.NET Core 接收 Webhook

切换到 Webhook 前确认用户需要这种连接模式，并已具备可由 KOOK 访问的回调地址。以下为单实例 ASP.NET Core 项目的独立 `Program.cs`，引用 `Kook.Net.Webhook.AspNet`。配置键名是示例约定。Bot 令牌、验证令牌和加密密钥用途不同，0.11.5 构造 Webhook 客户端时会检查后两者是否为 null。

```csharp
using Kook;
using Kook.Webhook.AspNet;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
string ReadSetting(string key) =>
    !string.IsNullOrWhiteSpace(builder.Configuration[key])
        ? builder.Configuration[key]!
        : throw new InvalidOperationException($"缺少配置项 {key}。");

builder.Services.AddKookAspNetWebhookClient(config =>
{
    config.TokenType = TokenType.Bot;
    config.Token = ReadSetting("KOOK_BOT_TOKEN");
    config.VerifyToken = ReadSetting("KOOK_VERIFY_TOKEN");
    config.EncryptKey = ReadSetting("KOOK_ENCRYPT_KEY");
    config.RoutePattern = "/kook";
});

var app = builder.Build();
var client = app.Services.GetRequiredService<KookAspNetWebhookClient>();
client.Ready += () =>
{
    Console.WriteLine("Webhook 客户端已就绪。");
    return Task.CompletedTask;
};
app.UseKookEndpoint();
await app.RunAsync();
```

- 将业务事件订阅放在 `RunAsync` 之前。这一实现复用网关事件模型，已有 `MessageReceived` 处理器可沿用。端点由 `UseKookEndpoint()` 映射为 POST。核对代理路径、请求体转发和平台验证请求，避免前置中间件读完请求体后不复位。
- 默认 `AutoLogin = true`。设为 false 时检查验证挑战是否已到达。此 ASP.NET 实现由 `IHostedService` 管理，手动调用客户端 `StartAsync` 或 `StopAsync` 会抛出 `NotSupportedException`。
- 同一主机多个不同 Bot 用不同服务键、路由与密钥，配对使用 `AddKeyedKookAspNetWebhookClient` 与 `UseKeyedKookEndpoint`。切勿把一个 Bot 的事件交给另一个实例授权。

## 只发送通知

普通 Bot 凭据用 `KookRestClient`。登录后调用下列方法，结束时由拥有者登出并释放。已有网关实例时直接传 `client.Rest`，不要对这个包装器单独登录、登出或释放。下面的 `NotificationSender.cs` 只向服务器文字频道发送转义后的文本。

```csharp
using Kook;
using Kook.Rest;

public static class NotificationSender
{
    public static async Task<Guid> SendAsync(KookRestClient rest, ulong channelId,
        string text, CancellationToken cancellationToken)
    {
        var options = new RequestOptions { CancellationToken = cancellationToken };
        if (await rest.GetChannelAsync(channelId, options) is not ITextChannel { Type: ChannelType.Text } channel)
            throw new InvalidOperationException("目标不是服务器文字频道。");

        options.RetryMode = RetryMode.AlwaysFail;
        var sent = await channel.SendTextAsync(Format.Sanitize(text), options: options);
        return sent.Id;
    }
}
```

只有管道凭据时用 `using var pipe = new Kook.Pipe.KookPipeClient(pipeUri);`，其中 `pipeUri` 是 `Uri`。若传入字符串，构造函数按访问令牌处理。直接 `await pipe.SendTextAsync(text)` 即得 `Guid`，不调用 Bot 登录流程。管道地址包含凭据，日志中也应隐藏。
