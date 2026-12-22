# 实体、权限与请求

## 先分清 ID 的含义

| 业务对象 | 类型 | 常见错误 |
| --- | --- | --- |
| 服务器、服务器频道、用户 | `ulong` | 用显示名或服务器公开编号代替内部 ID。跨 JavaScript 边界用十进制字符串传递大整数 |
| 服务器角色 | `uint` | 把用户 ID 传进角色方法。角色配置和授权记录应带服务器 ID |
| 消息 | `Guid` | 把发送结果当成消息对象。保存 `sent.Id` 及其所在会话 |
| 私聊会话 | `Guid` 的 `ChatCode` | 与对方的 `ulong` 用户 ID 混淆。`SocketDMChannel.Id` 隐藏了基类成员，接口之间传递时用 `ChatCode` 明确含义 |

同一个用户在每个服务器都有独立的昵称、角色和权限。全局 `IUser` 适合私聊和基础资料。授权、昵称、授予角色需要目标服务器的 `IGuildUser`。按服务器区分配置、限流和去重键。私聊没有默认服务器，绑定服务器前先核实成员身份和使用资格。

## 查缓存还是查网络

| 手头的对象 | 查找方法 | 结果边界 |
| --- | --- | --- |
| `KookSocketClient` | `GetGuild(id)`、`GetChannel(id)`、`GetUser(id)` | 同步读当前状态。返回空不能证明资源已删除 |
| 已知服务器频道 ID | `await client.GetChannelAsync(id, options)` | 优先读缓存，未命中可返回 REST 实体。按所需能力匹配接口，强转成 `SocketTextChannel` 可能失败 |
| 已知服务器和用户 ID | `guild.GetUser(id)` 或 `await client.Rest.GetGuildUserAsync(guildId, id, options)` | 前者为 Socket 缓存，后者返回 `RestGuildUser?`。不要假定 REST 查询会填充 Socket 缓存 |
| 网关事件的 `Cacheable<TEntity,TId>` | 先用 `Id`，再看 `HasValue`、`Value`，必要时 `await item.GetOrDownloadAsync()` | 下载可能返回空或抛异常。删除事件无法保证找回原内容，编辑后再查也无法恢复历史版本 |
| 指定服务器的成员列表 | `guild.Users`、`guild.HasAllMembers`、`guild.GetUsersAsync()` | 本地列表可能不全，`HasAllMembers` 可空。完整枚举与主动填充缓存是不同操作 |

**容易误用的接口**。在 0.11.5 中，`SocketGuild` 的显式实现 `IGuild.GetUserAsync` 直接包装 `GetUser(id)`，即使传 `CacheMode.AllowDownload` 也只查本地。需要 REST 补查时明确调用 `client.Rest`。像语音频道这样的对象，即使 REST 类型实现同一个接口，也可能不支持连接操作。

下面的 `MemberLookup.cs` 适合展示成员信息。需要最新权限判断时跳过本地快速路径。不要用“成员不存在”吞掉网络异常。

```csharp
using Kook;
using Kook.WebSocket;

public static class MemberLookup
{
    public static async Task<IGuildUser?> FindAsync(KookSocketClient client,
        ulong guildId, ulong userId, CancellationToken cancellationToken)
    {
        if (client.GetGuild(guildId)?.GetUser(userId) is { } cached)
            return cached;

        var options = new RequestOptions { CancellationToken = cancellationToken };
        return await client.Rest.GetGuildUserAsync(guildId, userId, options);
    }
}
```

- `SocketGuild.IsAvailable` 反映服务器基础数据可用性。需要刷新服务器时查看 `guild.UpdateAsync()`。确实需要缓存整个成员表时再选择 `guild.DownloadUsersAsync()` 或 `AlwaysDownloadUsers`。语音状态和助力信息分别有 `DownloadVoiceStatesAsync`、`DownloadBoostSubscriptionsAsync` 和对应的 `AlwaysDownload...` 配置。避免在每次交互时全量下载。
- `SocketTextChannel` 也有派生类 `SocketVoiceChannel`，REST 侧也有类似继承。只允许普通文字频道时再检查 `channel.Type == ChannelType.Text`。帖子相关操作查 [帖子接口](https://kooknet.dev/quick_reference/http_api/thread.html)，使用帖子、评论、回复各自的 ID。
- 事件参数可能是活动缓存对象。异步排队前复制服务器、频道、消息、操作者 ID 和当时需要的值，执行敏感操作前重新核对状态。不要把整个 SDK 对象图直接持久化或跨进程传递。

## 服务器与频道权限

1. **确认操作范围**。消息事件以真实来源服务器、频道、发送人为准。回调再校验消息归属、点击者与有效期。跨服务器操作时，不接受来自另一个服务器的同名角色或昵称作为授权。
2. **检查两方身份**。调用者是否获准发起业务操作，Bot 是否获准代为执行，分别处理。服务器级查 `member.GuildPermissions`。频道级查 `member.GetPermissions(targetChannel)`，结合 `ViewChannel`、`SendMessages`、`ManageMessages` 等能力。覆盖权限可能改变结果，尤其是指令频道与实际目标不同的场景。
3. **区分未知与拒绝**。Bot 自身在服务器内的身份可从 `guild.CurrentUser` 取，可能为空。成员角色、服务器基础数据或目标频道权限覆盖不全时先补查。REST 成员在所属服务器不可用时读取 `GuildPermissions` 可能抛出异常。无法验证时不要执行写操作。
4. **确认 API 结果**。预检查与实际写入之间仍可能有变更。单独处理服务端拒绝、目标已离开和网络失败。结果未确认时不要向用户声称已成功。

### 例子：回应领取角色

- 配置一条明确的映射 `(guildId, channelId, messageId, emoteId) → roleId`。在 `ReactionAdded` 中只处理匹配的事件，过滤自身与无关账号。用户 ID 直接取回调的 `user.Id`，实体按需下载。
- 从目标服务器用 `guild.GetRole(roleId)` 取角色，按运营配置限制可领取的普通角色（`RoleType.UserCreated`），复核角色当前权限。排除全体成员、托管角色与高权限角色。检查 Bot 的 `ManageRoles` 和角色层级。KOOK 中 `IRole.Position` 越小越靠近顶部。
- 用 `IGuildUser? member = await user.GetOrDownloadAsync();` 获取成员，处理空值与下载失败。`SocketGuildUser` 通过显式接口实现 `IGuildUser.RoleIds`，直接使用具体类型时看 `Roles`。若 `member.RoleIds` 已包含该角色则无需再授予。其它情况在授权通过后调用 `await member.AddRoleAsync(roleId, options)`。对同一服务器、用户和角色串行处理，记录授予来源，避免重复事件或并发覆盖。
- 收到 `ReactionRemoved` 时先确认本规则曾授予该角色且没有其它有效来源，才调用 `RemoveRoleAsync`。人工已有的角色应保留。相关事件签名见[消息与交互](messages.md)。

## 分页与请求策略

注意静态类型。具体的 `SocketGuild.GetUsersAsync()` 返回按页异步枚举，显式的 `IGuild.GetUsersAsync()` 返回一个集合任务。`IMessageChannel.GetMessagesAsync` 也按页返回。只需少量结果时限制数量并尽早退出。真正要收集所有页时才执行 `await pages.FlattenAsync()`。

下例 `RecentMessages.cs` 在支持历史查询的文字频道中，最多检查 `limit` 条不同消息，返回其中指定作者的消息 ID。缓存与 REST 分页的交界处可能重复包含作为起点的消息，按 ID 去重并在达到上限后停止。不要假定每页数量固定或一定能取齐。

```csharp
using Kook;

public static class RecentMessages
{
    public static async Task<List<Guid>> ByAuthorAsync(IMessageChannel channel,
        ulong authorId, int limit, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        var options = new RequestOptions { CancellationToken = cancellationToken };
        HashSet<Guid> seen = new();
        List<Guid> ids = new();
        await foreach (var page in channel.GetMessagesAsync(limit, options: options))
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (IMessage message in page)
            {
                if (!seen.Add(message.Id))
                    continue;
                if (message.Author.Id == authorId)
                    ids.Add(message.Id);
                if (seen.Count >= limit)
                    return ids;
            }
        }
        return ids;
    }
}
```

- `RequestOptions.Timeout` 以毫秒计，0.11.5 默认值来自 `KookConfig.DefaultRequestTimeout`（6000）。给后台工作传入取消令牌，并给整项业务单独设置截止时间。不要共享可变的每请求配置。
- `RetryMode` 默认为沿用客户端配置，`KookConfig.DefaultRetryMode` 默认是 `AlwaysRetry`。发送消息、发奖等写操作要考虑超时后实际已成功的情况。按需设置 `RetryMode.AlwaysFail` 限制超时和 502 重试，同时保留业务去重。它不保证在所有情况下只发一次 HTTP 请求。
- 0.11.5 的 REST 请求桶处理 429 时可能等待并重新排队。`RatelimitCallback` 还可能在正常响应时收到限流信息，不能把回调次数当成 429 次数。观察 `Remaining`、`ResetAfter`、`IsGlobal` 等字段，不在回调里立即重发。
- `Kook.Net.RateLimitedException` 继承 `TimeoutException`，要单独处理就先捕获前者。`Kook.Net.HttpException` 主要看 `HttpCode`、`KookCode` 与脱敏后的错误信息。权限与参数错误修正后再试，写入结果不明时先对账。
