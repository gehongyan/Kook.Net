---
uid: Guides.QuickReference.Startup.Webhook
title: Webhook 客户端
---

# Webhook 客户端

Webhook 客户端的抽象类是 `KookWebhookClient`。

## ASP.NET 实现

### 单实例

```csharp
using Kook;
using Kook.Net.Webhooks.AspNet;
using Kook.Webhook.AspNet;

// 创建服务主机构建器
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// 添加 KookAspNetWebhookClient 服务并进行必要的配置
builder.Services.AddKookAspNetWebhookClient(config =>
{
    // 包含 KookRestConfig 及 KookSocketConfig 的全部配置项，此处略

    // 由 KookWebhookConfig 提供的配置项
    // Webhook 负载验证令牌
    config.VerifyToken = builder.Configuration["KOOK_VERIFY_TOKEN"];
    // Webhook 负载解密密钥
    config.EncryptKey = builder.Configuration["KOOK_ENCRYPT_KEY"];
    // 设为 false 时等待 Webhook 验证挑战后再登录
    config.AutoLogin = true;
    // Webhook 提供程序，此处为由 KookAspNetWebhookConfig 设置的默认值
    config.WebhookProvider = DefaultAspNetWebhookProvider.Instance;

    // 由 KookAspNetWebhookConfig 提供的配置项
    // 令牌类型
    config.TokenType = TokenType.Bot;
    // 令牌
    config.Token = builder.Configuration["KOOK_BOT_TOKEN"];
    // 是否验证令牌格式
    config.ValidateToken = true;
    // 请求的路由终结点
    config.RoutePattern = "kook";
});

// 构建服务主机
WebApplication app = builder.Build();

// 在启动服务前订阅事件
var client = app.Services.GetRequiredService<KookAspNetWebhookClient>();
client.Ready += () => Task.CompletedTask;

// 配置 Webhook 终结点
app.UseKookEndpoint();

// 启动服务主机
await app.RunAsync();
```

### 多实例

```csharp
using Kook;
using Kook.Webhook.AspNet;

const string FooClientName = "Foo"; // 客户端名称，用于指定容器内多客户端实例的服务键及配置项的名称
const string BarClientName = "Bar"; // 客户端名称，用于指定容器内多客户端实例的服务键及配置项的名称

// 创建服务主机构建器
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// 添加 KookAspNetWebhookClient 键控服务并进行必要的配置
builder.Services.AddKeyedKookAspNetWebhookClient(FooClientName, new KookAspNetWebhookConfig
{
    TokenType = TokenType.Bot,
    Token = builder.Configuration["FOO_BOT_TOKEN"],
    VerifyToken = builder.Configuration["FOO_VERIFY_TOKEN"],
    EncryptKey = builder.Configuration["FOO_ENCRYPT_KEY"],
    RoutePattern = "kook-foo"
});
builder.Services.AddKeyedKookAspNetWebhookClient(BarClientName, new KookAspNetWebhookConfig
{
    TokenType = TokenType.Bot,
    Token = builder.Configuration["BAR_BOT_TOKEN"],
    VerifyToken = builder.Configuration["BAR_VERIFY_TOKEN"],
    EncryptKey = builder.Configuration["BAR_ENCRYPT_KEY"],
    RoutePattern = "kook-bar"
});

// 构建服务主机
WebApplication app = builder.Build();

// 为每个键控实例分别配置其 Webhook 终结点
app.UseKeyedKookEndpoint(FooClientName);
app.UseKeyedKookEndpoint(BarClientName);

// 启动服务主机
await app.RunAsync();
```

## HTTP Listener 实现

```csharp
using Kook;
using Kook.Net.Webhooks.HttpListener;
using Kook.Webhook.HttpListener;

// 创建基于 HTTP Listener 的 Webhook 客户端
using var webhookClient = new KookHttpListenerWebhookClient(new KookHttpListenerWebhookConfig
{
    // 包含 KookRestConfig 及 KookSocketConfig 的全部配置项，此处略

    // 由 KookWebhookConfig 提供的配置项
    // Webhook 负载验证令牌
    VerifyToken = Environment.GetEnvironmentVariable("KOOK_VERIFY_TOKEN"),
    // Webhook 负载解密密钥
    EncryptKey = Environment.GetEnvironmentVariable("KOOK_ENCRYPT_KEY"),
    // 使用 KookHttpListenerWebhookConfig 的默认提供程序
    WebhookProvider = DefaultHttpListenerWebhookProvider.Instance,

    // 由 KookHttpListenerWebhookConfig 提供的配置项
    // 用于 HttpListener 的 URI 前缀列表
    UriPrefixes =
    [
        "http://localhost:5043/",
        "http://127.0.0.1:5043/"
    ],
    // HttpListener 崩溃后自动重启的时间间隔
    // Timeout.InfiniteTimeSpan 表示终止服务但不终止进程
    // 其它小于 0 的时间间隔表示不自动重启并终止进程
    // TimeSpan.Zero 表示立即重启 HttpListener
    // 其它大于 0 的时间间隔表示等待指定的时间间隔后重启 HttpListener
    AutoRestartInterval = TimeSpan.FromSeconds(5),

});

// Token
string token = Environment.GetEnvironmentVariable("KOOK_BOT_TOKEN")
    ?? throw new InvalidOperationException("请设置环境变量 KOOK_BOT_TOKEN。");
// 登录
await webhookClient.LoginAsync(TokenType.Bot, token);
// 启动
await webhookClient.StartAsync();
// 控制台示例中等待用户按下回车键
Console.ReadLine();
// 停止
await webhookClient.StopAsync();
// 登出
await webhookClient.LogoutAsync();
```
