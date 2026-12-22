# 文本命令

已有 `CommandService` 时，先找现有的消息订阅、前缀规则和模块注册点。只加一条命令通常只需改模块。一个固定的关键词回复也可以直接使用消息事件。需要参数解析、别名或权限检查时，再接入 `Kook.Commands`。

## 从消息到命令

以下三个文件使用 `Kook.Net` 0.11.5，也可分别引用同版本的 `Kook.Net.WebSocket` 和 `Kook.Net.Commands`。示例使用 .NET 10 和 C# 12 以上语法。

在控制台程序里，保留原有的客户端和启停逻辑，移除会重复处理 `!ping` 的旧订阅。引入 `Bot.Commands` 和 `Kook.Commands`，在创建 `client` 后、启动网关前依次执行以下语句，变量作用域覆盖客户端运行期。

1. 没有业务依赖时用 `using var services = new System.ComponentModel.Design.ServiceContainer();` 提供空的服务容器。已有宿主时直接传入宿主的 `IServiceProvider`，让宿主管理其生命周期。
2. 创建 `using var commands = new CommandService(new CommandServiceConfig { ThrowOnError = false });`。已有命令服务时复用它。
3. 执行 `using var router = new TextCommandRouter(client, commands, services);` 和 `await router.InitializeAsync();`。每个客户端初始化一次，重连时不要在 `Ready` 中重复注册。

### TextCommandRouter.cs

```csharp
using System;
using System.Threading.Tasks;
using Kook;
using Kook.Commands;
using Kook.WebSocket;

namespace Bot.Commands;

public sealed class TextCommandRouter(
    KookSocketClient client, CommandService commands, IServiceProvider services) : IDisposable
{
    public async Task InitializeAsync()
    {
        commands.Log += OnLogAsync;
        await commands.AddModulesAsync(typeof(UtilityModule).Assembly, services);
        commands.CommandExecuted += OnExecutedAsync;
        client.MessageReceived += OnMessageAsync;
        client.DirectMessageReceived += OnMessageAsync;
    }

    private async Task OnMessageAsync(SocketMessage raw, SocketUser author, ISocketMessageChannel channel)
    {
        if (raw is not SocketUserMessage { Source: MessageSource.User } message ||
            author.Id == client.CurrentUser?.Id)
            return;

        int argPos = 0;
        if (!message.HasCharPrefix('!', ref argPos) &&
            !(client.CurrentUser is { } self && message.HasMentionPrefix(self, ref argPos)))
            return;

        var context = new SocketCommandContext(client, message);
        await commands.ExecuteAsync(context, argPos, services);
    }

    private static async Task OnExecutedAsync(
        CommandInfo? command, ICommandContext context, Kook.Commands.IResult result)
    {
        if (result.IsSuccess || result.Error == CommandError.UnknownCommand)
            return;

        string hint = result.Error switch
        {
            CommandError.BadArgCount or CommandError.ParseFailed when command?.Name == "roll"
                => "用法为 !roll 或 !roll 20，面数范围为 2 到 100。",
            CommandError.BadArgCount or CommandError.ParseFailed => "请检查参数个数和格式。",
            CommandError.UnmetPrecondition => "当前会话或权限不满足命令要求。",
            CommandError.ObjectNotFound => "没有找到指定对象。",
            CommandError.MultipleMatches => "匹配到多个对象，请使用明确的 ID。",
            _ => "命令执行失败。"
        };

        try
        {
            await context.Channel.SendTextAsync(hint);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"发送错误提示失败 {context.Message.Id} {ex.GetType().Name}");
        }
    }

    private static Task OnLogAsync(LogMessage entry)
    {
        if (entry.Exception is CommandException ex)
            Console.Error.WriteLine($"{ex.Command.Name} {ex.Context.Message.Id} {ex.InnerException?.GetType().Name}");
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        client.MessageReceived -= OnMessageAsync;
        client.DirectMessageReceived -= OnMessageAsync;
        commands.CommandExecuted -= OnExecutedAsync;
        commands.Log -= OnLogAsync;
    }
}
```

两个事件的首参都是 `SocketMessage`。频道事件的后两参是 `SocketGuildUser`、`SocketTextChannel`，私聊事件则是 `SocketUser`、`SocketDMChannel`，可共用上面参数类型较宽的处理器。只支持频道命令时可去掉私聊订阅。使用多字符前缀时换成 `message.HasStringPrefix("bot ", ref argPos)`。提及前缀要求提及后有空格，如在客户端实际提及机器人后输入空格再输入 `ping`。

前缀检查会更新 `argPos`。用位置重载时直接传这个值，它还会尝试从图文混排卡片提取命令内容。若已自行提取、去除前缀，则用 `ExecuteAsync(context, input, services)`，其中 `input` 类似 `roll 20`。

### UtilityModule.cs

```csharp
using System;
using System.Threading.Tasks;
using Kook;
using Kook.Commands;

namespace Bot.Commands;

public sealed class UtilityModule : ModuleBase<SocketCommandContext>
{
    [Command("ping")]
    [Alias("测试")]
    public Task PingAsync() => ReplyTextAsync("pong");

    [Command("roll")]
    public Task RollAsync([OverrideTypeReader(typeof(SidesReader))] int sides = 6)
        => ReplyTextAsync($"掷出 {Random.Shared.Next(1, sides + 1)} 点");

    [Command("guild")]
    [RequireContext(ContextType.Guild)]
    [RequireBotPermission(ChannelPermission.SendMessages)]
    public Task GuildAsync() => ReplyTextAsync($"服务器 ID 为 {Context.Guild!.Id}");
}
```

### SidesReader.cs

```csharp
using System;
using System.Threading.Tasks;
using Kook.Commands;

namespace Bot.Commands;

public sealed class SidesReader : TypeReader
{
    public override Task<TypeReaderResult> ReadAsync(
        ICommandContext context, string input, IServiceProvider services)
        => Task.FromResult(int.TryParse(input, out int sides) && sides is >= 2 and <= 100
            ? TypeReaderResult.FromSuccess(sides)
            : TypeReaderResult.FromError(CommandError.ParseFailed, "面数范围为 2 到 100。"));
}
```

## 模块发现与命令签名

- 自动发现需要公开、非抽象、无未绑定泛型参数的模块。按模块类型定位程序集，尤其是命令写在独立类库时。按需用 `[DontAutoLoad]` 排除顶层模块，或改为显式执行 `await commands.AddModuleAsync<UtilityModule>(services);`。避免对同一模块同时扫描和手动添加。
- `SocketCommandContext` 在 `Kook.Commands` 命名空间。为跨客户端复用模块，可继承非泛型 `ModuleBase`，通过 `ICommandContext` 的接口属性工作。传入的上下文必须能赋给模块的上下文类型。私聊中 `Context.Guild` 为空。
- 命令是带 `[Command]` 的非泛型实例方法。返回类型声明为 `Task` 或 `Task<RuntimeResult>`，声明为 `Task<MyResult>`、`ValueTask` 或静态方法都无法被发现。业务失败可以返回自定义 `RuntimeResult` 子类实例，由 `CommandExecuted` 识别。
- 默认命令名忽略大小写，多余参数报错。用模块的 `[Group("music")]` 加方法的 `[Command("play")]` 实现 `!music play`。同名重载用 `[Priority(1)]` 等消除优先级歧义。多个重载都可能参与先决条件检查与解析，避免在这些阶段产生业务副作用。

## 参数解析

- 普通参数允许省略时要有默认值，例如 `IUser? user = null`。仅标注可空不会设置默认值。单个含空格的参数可加引号。末尾参数用 `[Remainder] string query` 接收剩余整段内容，或用 `params int[] numbers` 逐项读取。若语法是 `!list page: 2 title: "a b"`，可在最后放一个带 `[NamedArgumentType]` 的类参数，该类应有公开无参构造函数和可写的同名属性。
- `[OverrideTypeReader]` 可限定单个参数的解析方式。自定义业务类型可在加载模块前调用 `commands.AddTypeReader<T>(reader)`。替换已有的默认读取器会影响其他绑定到它的参数，已加载模块仍引用原来的读取器。读取器会复用，把每次命令的状态保存在局部变量里。
- `IUser` 或 `IGuildUser` 参数的内置读取器按提及、ID、名称等查缓存，即使给出 ID 也可能返回 `ObjectNotFound`。需要按 ID 补查时，可接收 `ulong` 再用 `client.Rest.GetGuildUserAsync(guildId, userId)` [查询成员](entities.md)，处理空结果与请求失败。管理操作遇到同名用户时保留 `MultipleMatches` 提示，避免用 `MultiMatchHandling.Best` 自动选人。

## 权限与帮助命令

- 限制场景用 `[RequireContext(ContextType.Guild)]` 或 `[RequireContext(ContextType.DM)]`。管理命令分别检查调用人和机器人，如同时加 `[RequireUserPermission(GuildPermission.BanMembers)]` 与 `[RequireBotPermission(GuildPermission.BanMembers)]`。频道权限特性检查命令所在频道，跨频道操作还需检查目标频道。
- 默认条件都要通过，**同一层级里指定同一个非空 Group 的条件只需一个通过**。不要把必须同时满足的权限放进同一组。实现业务限制时，继承 `PreconditionAttribute` 检查命令上下文，或继承 `ParameterPreconditionAttribute` 检查解析后的参数值，重写 `CheckPermissionsAsync`。
- 生成帮助列表可用 `await commands.GetExecutableCommandsAsync(context, services)` 过滤模块和命令先决条件，再显示 `Aliases`、`Summary`、`Parameters`。它会并发检查多条命令，参数先决条件仍需在实际调用时检查。避免让并发检查共享非线程安全的数据库上下文。

## 生命周期与故障定位

1. **模块加载失败**。框架在构建模块时就会实例化它，执行每条命令时再创建实例并设置 `Context`。模块仅保留一个实例构造函数。构造参数和公开可写实例属性都会从服务提供程序解析，排除属性可用 `[DontInject]`。构造函数里不要访问 `Context`，也别把跨命令状态存在模块字段中。
2. **耗时命令拖慢网关**。默认 `RunMode.Sync` 会等待命令完成。指定 `[Command("report", RunMode = RunMode.Async)]` 后，解析和先决条件检查仍在分派前执行，成功分派后 `ExecuteAsync` 可先返回成功。最终结果看 `CommandExecuted`，异常看 `CommandService.Log`。不要在返回值处理和事件处理中各回一次。需要限流、排队或停机等待时，把任务与必要的 ID、输入快照交给有界后台队列。
3. **作用域已释放**。命令服务不会自动创建 DI 作用域。对 `RunMode.Async`，在 `ExecuteAsync` 返回时就释放传入的作用域可能导致后台执行失败。需要 scoped 依赖时，可向模块注入 `IServiceScopeFactory`，在实际命令体内创建作用域，解析并等待业务服务完成后再释放。
4. **没有预期回复**。检查 `commands.Search("roll 20").IsSuccess` 以验证命令注册和名称查找，这一步不解析参数。再执行 `var result = await commands.ValidateAndGetBestMatch(search, context, services);`。返回值的静态类型是 `IResult`，用 `result is MatchResult match` 先做模式匹配，再检查 `match.Pipeline` 中的 `ParseResult` 或 `PreconditionResult`。找到了候选命令也可能解析失败。

离线验证时，为可能访问网络的先决条件和读取器提供替身。`RequireContext` 检查 `ICommandContext.Channel` 是否实现 `IGuildChannel` 或 `IDMChannel`。模拟私聊时同时让 `Guild` 返回空，只设 `Guild` 不足以测试会话类型。

回归用例包括频道及私聊 `!ping`、别名 `!测试`、提及后加空格、`!roll` 默认六面、`!roll 101` 仅提示一次、私聊 `!guild` 拒绝、未知命令及机器人消息静默、重连后无重复回复。错误提示尽量使用稳定的业务文案，不将异常、原始输入或 `ErrorReason` 原样发回频道。
