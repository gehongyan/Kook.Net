---
uid: Guides.Concepts.ManageConnections
title: 管理连接
---

# 管理 Kook.Net 中的连接

在 Kook.Net 中，一旦客户端启动，除非客户端被手动关闭，
否则其与 KOOK 网关之间将会尝试一直保持连接。

## 用法

要启动连接，请在客户端上调用 `StartAsync` 方法，这会启动一个 WebSocket 连接。
要终止连接，请在客户端上调用 `StopAsync` 方法，这会关闭任何已经打开的 WebSocket 连接。

由于启动/终止方法仅向底层连接管理器发送信号，指示其启动/终止连接，
启动/终止连接的操作是异步执行的，因此**这些方法会在启动/终止操作真正被执行前返回**。

因此，您需要订阅基于连接状态的事件，来准确地了解客户端何时启动/终止了连接。

[KookSocketClient] 提供 `Connected` 和 `Disconnected` 事件，分别表示网关连接建立和断开。
请在启动前订阅这些事件。需要在客户端就绪时运行的逻辑可以订阅 `Ready`。

`Ready` 的触发时机取决于 [启动缓存模式](xref:Kook.WebSocket.StartupCacheFetchMode)。
`Synchronous` 会等待服务器基础数据下载任务完成，`Asynchronous` 在后台下载，`Lazy` 则按需获取。
默认的 `Auto` 会根据服务器数量选择模式。因此，处理 `Ready` 时仍需确认目标服务器的
`IsAvailable` 和所需的频道、成员等是否已在缓存中。完整成员列表和语音状态需要另行按需下载。

[KookSocketClient]: xref:Kook.WebSocket.KookSocketClient

## 重连

> [!TIP]
> 避免在网关线程上运行耗时代码！如果网关发生了如事件章节中所描述的死锁，
> 连接管理器将无法恢复并重新连接。

假设客户端由于网络波动、KOOK 服务端的重连请求或错误导致客户端断开连接，
而不是业务逻辑代码造成的死锁，客户端将会一直尝试重连并继续之前的会话。

不必担心如何维护连接，连接管理器的设计保证了重连机制的正常运行。
如果您的客户端没能成功地重连，或许这是一个 Bug，快来 [KOOK Kook.Net 社区] 找我反馈吧！

[events]: xref:Guides.Concepts.Events

[KOOK Kook.Net 社区]: https://kaihei.co/EvxnOb
