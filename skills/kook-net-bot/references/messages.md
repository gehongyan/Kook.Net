# 消息、卡片与交互

以下示例使用 Kook.Net 0.11.5。消息、构建器和大部分扩展方法在 `Kook`，网关事件在 `Kook.WebSocket`，卡片 JSON 工具在 `Kook.Rest`。

## 选对收发对象

| 需求 | 调用方式 | 行为 |
| --- | --- | --- |
| 向当前频道发言 | `await channel.SendTextAsync("已收到")` | 频道和私聊的文本都会按 KMarkdown 发送 |
| 回应某条消息 | `await message.ReplyTextAsync("已收到")` | 保留回复目标 ID，默认不显示引用 |
| 显示引用 | `await message.ReplyTextAsync("已收到", isQuote: true)` | 同时带上被引用消息的 ID |
| 只有原消息 ID | `await channel.SendTextAsync("已收到", quote: new MessageReference(id))` | `id` 是同一会话内的 `Guid`。改用 `new MessageReference(replyMessageId: id)` 可以不显示引用 |
| 仅让触发者在服务器频道内看到 | `await message.ReplyTextAsync("仅你可见", isEphemeral: true)` | 主动发送用 `channel.SendTextAsync("仅你可见", ephemeralUser: user)` |
| 主动私聊 | `await user.SendTextAsync("通知")` | 需要后续操作时，用 `await user.CreateDMChannelAsync()` 取得私聊频道。私聊没有临时接收者参数 |

`MessageReceived` 的参数依次为 `SocketMessage`、`SocketGuildUser`、`SocketTextChannel`，`DirectMessageReceived` 则是 `SocketMessage`、`SocketUser`、`SocketDMChannel`。两者都返回 `Task`。`ReplyTextAsync`、`ReplyCardAsync`、`ReplyFileAsync` 作用于 `IUserMessage`，在事件中先用 `message is SocketUserMessage input` 匹配，再检查 `input.Source == MessageSource.User`，防止响应 Bot 消息。私聊用 `IDMChannel.ChatCode` 标识会话，别把它当成 `ulong` 服务器频道 ID。

### 选择输入内容与输出格式

- 匹配文字指令时，限定 `MessageType.Text` 和 `MessageType.KMarkdown`，用 `Content` 保留标签与位置。`RawContent` 是网关消息的可读原文，REST 取回的消息不保证提供它。展示时可用 `Resolve()` 将提及转换为名称，或用 `CleanContent` 进一步移除格式。做权限判断要比较 ID。
- 提及指定用户用 `user.KMarkdownMention` 或 `MentionUtils.KMarkdownMentionUser(userId)`，频道用 `KMarkdownMentionChannel(ulong)`，角色用 `KMarkdownMentionRole(uint)`。识别收到的提及可检查 `IMessage.MentionedUserIds`、`MentionedRoleIds`、`MentionedEveryone` 和 `MentionedHere`。
- 只转义插入的外部文本。例如 `await channel.SendTextAsync($"{user.KMarkdownMention}，结果为 {Format.Sanitize(result)}")`。`Format.Bold` 等方法只处理与该格式冲突的字符。希望原样展示时，卡片里用 `new PlainTextElementBuilder(text, emoji: false)`，同时关闭表情短代码解析。
- `MessageType.Card` 的 `Content` 可能是 JSON。要读结构就遍历 `message.Cards` 的 `Modules`，读图文混排可用 `input.TryExtractCardContent(out var text)`，普通交互卡片可能返回 `false`。聊天语音可用 `input.TryExtractChatVoiceUri(out var uri)` 识别，不能把所有音频附件当作聊天语音。

## 处理发送结果、编辑与删除

`await channel.SendTextAsync(...)`、`await channel.SendCardAsync(...)` 等返回 `Cacheable<IUserMessage, Guid>`。保存回执的 `Id` 即可定位新消息。`Value` 在发送成功时仍可能为空，确实需要消息实体时再用 `await sent.GetOrDownloadAsync()`，处理空结果及请求失败。

| 手头的数据 | 做法 |
| --- | --- |
| 频道和 Bot 已发送的消息 ID | `await channel.ModifyMessageAsync(sent.Id, p => p.Content = "已完成")`。按 ID 编辑时属性从空值开始，卡片需赋完整集合，如 `p.Cards = new ICard[] { updated }` |
| 已取得的 `IUserMessage` | `await sentMessage.ModifyAsync(p => p.Content = "已完成")`。此重载按原消息类型准备属性，只支持 KMarkdown 和卡片，卡片改 `Cards` |
| 模板消息 | 编辑时重新提供 `TemplateId` 和 `Parameters`。SDK 无法从接收的消息还原模板 ID。模板 ID 与消息 ID 类型不同 |
| 需要撤回的指定消息 | `await channel.DeleteMessageAsync(sent.Id)` 或 `await sentMessage.DeleteAsync()`。先核对来源、目标和操作权限 |

`Content` 与 `Cards` 不要同时赋值。编辑时的 `EphemeralUser` 只控制指定用户在本次会话中看到的更新，无法把已发的公开消息改成私密消息。消息已删除或权限不足时，向调用方报告失败，避免补发可能包含私密信息的新消息。

服务器频道的 `MessageUpdated` 回调依次接收变更前、变更后的两个 `Cacheable<IMessage, Guid>` 和 `SocketTextChannel`。旧值未命中缓存时，重新查询只能获得当前状态。`KookSocketConfig.MessageCacheSize` 在此版本默认为每个文字频道 10 条，设为 0 可关闭。`SocketDMChannel` 不缓存消息。

## 从发送确认卡片到处理按钮

以下示例只演示服务器频道中的确认操作。用户发送 `!ack`，Bot 发出一张卡片，五分钟内仅发起人可以确认一次。成功时更新原卡片并移除按钮。

把 `AcknowledgementCards.cs` 加到 Bot 项目。在启动客户端前创建 `using var acknowledgements = new AcknowledgementCards(client);`，让该实例存活到客户端停止。若已有命令分发器，把发卡逻辑接入对应命令，避免两处同时响应 `!ack`。

```csharp
using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Kook;
using Kook.WebSocket;

public sealed class AcknowledgementCards : IDisposable
{
    private const string ActionId = "ack:v1";
    private readonly KookSocketClient _client;
    private readonly ConcurrentDictionary<Guid,
        (ulong GuildId, ulong ChannelId, ulong OwnerId, DateTimeOffset ExpiresAt)> _pending = new();

    public AcknowledgementCards(KookSocketClient client)
    {
        _client = client;
        client.MessageReceived += OnMessageAsync;
        client.MessageButtonClicked += OnClickAsync;
    }

    private async Task OnMessageAsync(SocketMessage message, SocketGuildUser author,
        SocketTextChannel channel)
    {
        if (message is not SocketUserMessage input || input.Source != MessageSource.User ||
            input.Type is not (MessageType.Text or MessageType.KMarkdown) ||
            input.Content != "!ack" || author.Id == _client.CurrentUser?.Id)
            return;

        var button = new ButtonElementBuilder("确认", value: ActionId,
            click: ButtonClickEventType.ReturnValue);
        var card = new CardBuilder()
            .AddModule(new SectionModuleBuilder("请发起人在五分钟内确认。"))
            .AddModule(new ActionGroupModuleBuilder().AddElement(button))
            .Build();
        var sent = await input.ReplyCardAsync(card, isQuote: true);
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in _pending)
        {
            if (entry.Value.ExpiresAt <= now)
                _pending.TryRemove(entry.Key, out _);
        }
        _pending[sent.Id] = (channel.Guild.Id, channel.Id, author.Id, now.AddMinutes(5));
    }

    private async Task OnClickAsync(string value, Cacheable<SocketGuildUser, ulong> user,
        Cacheable<IMessage, Guid> message, SocketTextChannel channel)
    {
        if (value != ActionId || !_pending.TryGetValue(message.Id, out var pending) ||
            pending.GuildId != channel.Guild.Id || pending.ChannelId != channel.Id ||
            pending.OwnerId != user.Id || pending.ExpiresAt <= DateTimeOffset.UtcNow)
            return;

        if (!_pending.TryRemove(message.Id, out _))
            return;

        var completed = new CardBuilder(CardTheme.Success)
            .AddModule(new SectionModuleBuilder("已确认。"))
            .Build();
        await channel.ModifyMessageAsync(message.Id, p => p.Cards = new ICard[] { completed });
    }

    public void Dispose()
    {
        _client.MessageReceived -= OnMessageAsync;
        _client.MessageButtonClicked -= OnClickAsync;
    }
}
```

### 调整交互逻辑

- `ButtonClickEventType.ReturnValue` 触发回调，首个参数是按钮的 `Value`。`Link` 打开链接，默认的 `None` 不触发事件。若改用私聊，订阅 `DirectMessageButtonClicked`，参数依次为 `string`、`Cacheable<SocketUser, ulong>`、`Cacheable<IMessage, Guid>`、`SocketDMChannel`。
- 把按钮值用作动作标识。按 **Bot 发出的卡片消息 ID** 找到本地记录，结合点击者、会话和有效期校验。只比对 ID 无需下载实体。涉及角色授予等操作时，再检查点击者当前资格及 Bot 在目标服务器的权限。
- 示例先移除记录再更新卡片。重复点击只有一次能通过，进程重启或编辑失败后需重新发起。过期记录在下次发卡时清理。多实例或需要恢复的业务应在共享存储中做条件更新，分别记录业务结果和卡片展示状态，避免因编辑失败重复执行业务。
- 发送后从另一个事件接收点击。不要在原消息处理器中等待点击事件。需要耗时处理时，先提取 ID 和必要的输入快照，交给能记录异常的后台服务。
- 按钮没有反应时，先检查构建出的 JSON 中 `click` 是否为 `return-val`，再查事件订阅和授权判断。若自建了事件过滤器，注意此版本的网关处理器从 `PERSON` 下的 `message_btn_click` 读取点击事件，再根据是否有服务器 ID 分发。提前过滤掉所有 `PERSON` 事件会一并丢掉服务器内的点击。

### 选择卡片来源并离线检查

| 来源 | 用法 |
| --- | --- |
| C# 生成 | `CardBuilder.AddModule(...).Build()` 生成单张卡片。`SectionModuleBuilder(string)` 默认纯文本，显示 KMarkdown 需传 `isKMarkdown: true`。若把按钮用作段落的附加元素，设 `SectionAccessoryMode.Right` |
| 已有 JSON | 单个对象用 `CardJsonExtension.ParseSingle(json).Build()`。数组用 `CardJsonExtension.ParseMany(json).Select(b => b.Build()).ToArray()`，引入 `System.Linq` 后把结果交给 `SendCardsAsync`。解析和枚举都可能失败 |
| XML 模板 | 另装 `Kook.Net.CardMarkup`，引入 `Kook.CardMarkup`。用 `await CardMarkupSerializer.DeserializeAsync(new FileInfo(path))` 读取文件，`string` 重载接受 XML 正文。详见 [XML 卡片指南](https://kooknet.dev/guides/card_markup/intro.html) |

本地执行 `Build()` 并用 `card.ToJsonString()` 核对按钮 `click`、`value` 和文本类型。此版本的构建器限制每组 1 到 4 个按钮，按钮文本最长 40，纯文本和 KMarkdown 元素长度上限分别为 2000 和 5000。发送多张卡片时 SDK 合计检查最多 50 个模块，创建消息还会检查序列化后的内容长度 `KookConfig.MaxMessageSize`。按段落或模块拆分，避免截断标签和 JSON。

## 附件和表情回应

- 发送图片可用 `await channel.SendFileAsync(path, type: AttachmentType.Image)`。默认类型为 `File`。`AttachmentType.Audio` 会构建含音频模块的卡片。引用原消息发送文件可用 `await input.ReplyFileAsync(path, isQuote: true)`。
- 流重载需要文件名，如 `await channel.SendFileAsync(stream, "report.csv")`。此版本会尝试将流定位到开头，发送后释放流。若还需读取原始数据，传入独立流。自行构造 `FileAttachment` 时用 `using` 管理生命周期。
- 卡片需要资源 URL 或需要重复使用同一附件时，可先用 `var url = await client.Rest.CreateAssetAsync(path)` 上传。`new FileAttachment(new Uri(url), "cover.png", AttachmentType.Image)` 接受已有的 KOOK 资源地址，外部 URL 不能直接替代。
- 接收时查 `message.Attachments`，其中也可能有从卡片解析出的附件。`IAttachment.Url` 是字符串，`Filename` 和 `Size` 可能为空。保存前限制下载来源与实际字节数，自己生成本地文件名。
- 有消息实体时，`await message.AddReactionAsync(Emoji.Parse(":computer:"))`。只有发送回执时，服务器频道用 `await client.Rest.AddReactionAsync(sent.Id, emote)`，私聊用 `await client.Rest.AddDirectMessageReactionAsync(sent.Id, emote)`。处理自定义表情时比较 `IEmote.Id`，不依赖显示名。
- `ReactionAdded` 和 `ReactionRemoved` 的参数依次为 `Cacheable<IMessage, Guid>`、`SocketTextChannel`、`Cacheable<SocketGuildUser, ulong>`、`SocketReaction`。私聊的 `DirectReactionAdded` 和 `DirectReactionRemoved` 将中间两个参数换为 `Cacheable<SocketDMChannel, Guid>` 和 `Cacheable<SocketUser, ulong>`。
- 做回应领角色时，先匹配服务器、频道、指定消息 ID 和表情 ID，忽略 Bot 自己添加的初始回应。`reaction.User` 可能为空，用 `user.Id` 或按需调用 `await user.GetOrDownloadAsync()`。移除回应时只撤销本规则负责授予且没有其他有效来源的角色。
