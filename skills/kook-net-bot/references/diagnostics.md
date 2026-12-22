# 诊断与语音

## 逐层缩小故障范围

先记录 SDK 解析版本、接入模式、进程实例数、问题发生时间、连接或启动事件顺序、涉及的事件名和错误码。尽量用测试数据重现。公开日志省略令牌、连接 URL、私聊内容和完整请求体。某一步已证实正常时，直接检查下一步。

| 症状 | 先检查 | 能区分原因的证据 |
| --- | --- | --- |
| 启动后立刻退出 | 控制台是否等待退出信号，启动异常是否被吞掉，宿主是否在运行 | 在登录、启动、就绪、停止处记不同日志。构造客户端、设置登录状态和连接成功是不同阶段 |
| 显示已连接但收不到任何业务事件 | 同一令牌是否还跑在旧进程、开发机、容器或另一个副本中，平台连接方式是否匹配 | 核对实例和订阅实例，确认一个有效的网关接收端。不要直接启用 `AutoLogoutBeforeLogin`，它会让同一凭据的其它连接失去业务事件 |
| 只缺某类事件 | 对照 [网关事件](https://kooknet.dev/quick_reference/index.html) 查事件名、订阅范围、服务器与频道权限 | 在过滤前仅记事件名和关联 ID。检查 `client.GatewayIntents`，这是从网关报文填充的可空只读信息，不能照搬其它 SDK 的配置项 |
| 能收频道消息但没有私聊或按钮 | 私聊要订阅 `DirectMessageReceived`，频道和私聊按钮也分两个事件 | 确认按钮为 `ReturnValue`。记录消息 ID、会话与动作匹配是否成功。参考[消息与交互](messages.md) |
| 能收到消息但命令静默 | `Source`、实际内容类型、前缀匹配、模块所在程序集、访问条件与命令结果 | 检查命令是否已加载，再看 `CommandExecuted` 和 `CommandService.Log`。若错误提示也无法发送，单独排查发送权限 |
| 重连或热重载后一次回多条 | 重复订阅、同一路径既直接回复又分发命令、错误处理重复、业务重试 | 用同一消息 ID 分别统计入口次数、命令执行次数和实际发送次数。初始化移出 `Ready`，可重复创建的组件要成对退订 |
| 就绪后查不到用户或频道 | 服务器 `IsAvailable`、`HasAllMembers`、启动缓存模式、实体的实际运行时类型 | 对比同一个 ID 的缓存与 REST 结果，区分未下载、不可见、无权限、目标消失。见[实体与权限](entities.md) |
| 卡片旧内容丢失、编辑前后一样 | 检查 `MessageCacheSize`、缓存淘汰、是否在私聊中、是否保存了旧值快照 | 修改发生后下载只能看到当前内容。0.11.5 的频道 `MessageUpdated` 旧值缺失时其下载委托直接返回空 |
| 429、超时或重复发信 | 单事件请求数、循环分页、消费者并发、SDK 与应用层重试是否叠加 | 对比限流信息、调用耗时、取消来源、已取得的回执 ID。先限制并发并核实上次写入结果，避免无限重试 |
| Webhook 有访问记录但没业务事件 | 核对 POST 路由、验证挑战、令牌与密钥配置、代理请求体、`AutoLogin` | 区分 HTTP 已到达、验证完成、SDK 已分发三个阶段。不要通过关闭验证绕过失败 |

### 网关卡顿与异步任务

0.11.5 中 WebSocket 的 `HandlerTimeout` 默认 3000 毫秒。看到 `handler is blocking the gateway task` 时，SDK 在告警后仍会等待处理器。提高阈值只会推迟告警。`await Task.Run(...)` 同样让当前处理器等待。尤其要查有没有在回调里等待下一条消息、下一次点击或依赖网关继续处理的任务。

- 快速过滤、记录输入和轻量回复可以在事件处理器中完成。数据库批量操作、第三方服务、音频播放交给后台消费者。复制业务需要的 ID、时间与输入值，不跨线程长时间保留消息和成员实体。
- 用有界队列时，明确队列已满时是拒绝、合并还是持久化稍后重试。网关回调不应无限等待空位。需要顺序的工作按会话或业务键串行，重要动作在消费前再次核对权限和幂等键。
- 消费者捕获异常，记录关联 ID 与异常类型，传递停机令牌。停止时先停止接收新工作，再按业务需要排空或取消。仅切换命令的 `RunMode.Async` 无法处理积压和重启恢复。
- 如果项目使用 `KookSocketConfig.MessageQueueProvider`，检查它自己的容量和丢弃策略。SDK 的网关事件队列与业务任务队列可能分别造成延迟。

## 语音任务先选对能力

| 目标 | 做法 |
| --- | --- |
| 用户发来一条聊天语音 | 在用户消息上用 `TryExtractChatVoiceUri` 识别，确认返回值后再按需求处理媒体 |
| 发音频附件 | 用 `SendFileAsync` 和 `AttachmentType.Audio`，不需要连接语音频道 |
| 判断成员加入或离开语音频道 | 订阅 `UserConnected`、`UserDisconnected`，参数依次是 `Cacheable<SocketGuildUser, ulong>`、`SocketVoiceChannel`、`DateTimeOffset` |
| 静音或语音状态变化 | `UserVoiceStateUpdated` 接收可延迟加载的成员以及变更前、后的 `SocketVoiceState`，需要初始状态时核对 `DownloadVoiceStatesAsync` |
| 向频道实时播放 | 用 `SocketVoiceChannel` 建立语音连接，按输出流要求编码和写入 |

### 播放单段 PCM

从就绪的 `SocketGuild` 调 `GetVoiceChannel(channelId)`。REST 的 `RestVoiceChannel` 虽然实现了 `IAudioChannel`，但调用连接方法会抛出 `NotSupportedException`。检查目标、连接权限、发言权限、频道密码与原生 Opus 库。把播放放在后台工作或异步命令中。

以下 `PcmPlayer.cs` 假定独占这个频道的一次播放，输入是 48 kHz、双声道、16 位有符号小端的原始 PCM 字节流。调用方负责关闭输入，并按音频时长和允许的延迟传入有截止时间的取消令牌。正常结束时等待缓冲排空，取消或失败时断开连接。

```csharp
using Kook.Audio;
using Kook.WebSocket;

public static class PcmPlayer
{
    public static async Task PlayOnceAsync(ISocketAudioChannel channel, Stream pcm,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IAudioClient audio = await channel.ConnectAsync()
            ?? throw new InvalidOperationException("未取得语音客户端。");
        try
        {
            const int frameBytes = 48000 * 2 * sizeof(short) * 40 / 1000;
            byte[] frame = new byte[frameBytes];
            await using var output = audio.CreatePcmStream(AudioApplication.Music, bufferMillis: 40);
            while (true)
            {
                int count = await pcm.ReadAtLeastAsync(frame, frameBytes,
                    throwOnEndOfStream: false, cancellationToken: cancellationToken);
                if (count == 0)
                    break;

                Array.Clear(frame, count, frameBytes - count);
                await output.WriteAsync(frame, 0, frameBytes, cancellationToken);
            }
            await output.FlushAsync(cancellationToken);
        }
        finally
        {
            await channel.DisconnectAsync();
        }
    }
}
```

- 0.11.5 每帧 40 毫秒，对应 7680 字节。编码器不会在 `FlushAsync` 时自动补齐尾帧。缓冲流要等预装满才开始发送，默认缓冲 1000 毫秒，短提示音可能在排空时一直等待。因此示例把尾帧补零，并把预缓冲设为一帧。连续播放长音频时可根据抖动情况增大预缓冲，确保输入足以启动发送。
- 播放普通音频文件需先解码。FFmpeg 向标准输出写 PCM 的参数示例为 `-i input.mp3 -vn -ac 2 -ar 48000 -f s16le pipe:1`。通过参数列表传入可信文件路径，分开读取二进制输出和错误流，结束时检查退出码。取消时也要回收转码进程。
- `CreatePcmStream` 执行 Opus 编码。已正确分帧的 Opus 数据才适合 Opus 输出流，不能把 MP3、带文件头的 WAV 或整个容器文件直接写进去。检查部署系统与 CPU 架构能否加载对应的原生库。
- 点歌队列由一个播放器持有连接并顺序处理曲目，停止、跳过和清空队列分别定义。避免每个请求并发 `ConnectAsync` 导致互相断开。更多细节见 [语音推流](https://kooknet.dev/guides/voice/sending-voice.html)。

## 分层验证

1. 本地构建实际项目。无令牌时验证配置错误，使用替身或固定输入测试命令解析、权限条件、重复点击、队列满与取消。卡片可离线构建并检查 JSON。
2. 若获准联调，在明确的测试服务器选择最小操作。先验证就绪与目标事件，再验证一次响应、无权限路径和重连行为。语音用短音频验证实际可听、停止与释放。
3. 报告通过的验证层级。编译不能证明平台权限、回调可达、原生库可加载或听众能收到音频。
