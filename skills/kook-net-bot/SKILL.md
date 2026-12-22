---
name: kook-net-bot
description: 用 C# 和 Kook.Net 开发、调试或审查 KOOK（开黑啦）机器人。适用于创建 Bot、接入网关或 Webhook、添加文本命令与卡片交互、处理权限、缓存和语音，或排查 Kook.Net 事件与 REST 调用。面向使用 SDK 的应用开发，不用于其它语言的 KOOK SDK 或 Kook.Net 自身的打包发布。
license: MIT
---

# 用 Kook.Net 开发 KOOK Bot

先定位 Bot 项目的启动入口、目标框架和实际引用的包。已有项目沿用它的客户端、依赖注入、命令分发和配置约定。只改一条命令时，优先找现有模块。新建项目时按用户需求选择一种接入方式。

## 按任务取用

下面的文件相对于本 Skill 目录。只读取当前任务需要的部分。

| 任务 | 先看哪里 | 要做的判断 |
| --- | --- | --- |
| 新建控制台 Bot、WebSocket、托管服务、Webhook、REST、Pipe | [接入与生命周期](references/clients.md) | 是否收事件、谁负责启停、是否已有宿主 |
| 想要最小可运行的频道 `!ping` | [Program.cs 模板](assets/Program.cs.txt) | 复制到新项目后改名为 `Program.cs`，保留现有项目的入口 |
| 文本命令、前缀、参数、权限特性、依赖注入、错误回复 | [文本命令](references/commands.md) | 复用模块与分发器，区分频道和私聊 |
| 私信、引用、KMarkdown、卡片、按钮、附件、表情回应 | [消息与交互](references/messages.md) | 核对事件签名、回执 ID 和操作人 |
| 查用户、发角色、管理频道、REST 分页或缓存未命中 | [实体、权限与请求](references/entities.md) | 区分用户与服务器成员、缓存与远程结果 |
| 登录成功没事件、重复回复、网关阻塞、限流、语音推流 | [诊断与语音](references/diagnostics.md) | 沿事件和请求路径收集证据，先做离线验证 |

## 确认项目版本和公开 API

示例以 [Kook.Net v0.11.5](https://github.com/gehongyan/Kook.Net/tree/v0.11.5) 为基线。先查看目标项目的 `.csproj`、集中包版本文件和锁文件。必要时检查还原后的 `obj/project.assets.json`，或用 `dotnet list <项目文件> package --include-transitive` 核实目标框架实际解析的版本。

区分 NuGet 包名 `Kook.Net.WebSocket`、命名空间 `Kook.WebSocket` 和通用扩展方法所在的 `Kook`。留意显式接口实现、继承的事件和可空返回值。不要从 Discord.Net 类推类型、意图配置或命令注册流程。

### [可选] 用 Kook.Net 文档 MCP 核实细节

已接入时，遇到不确定的签名、重载或运行行为，优先用文档 MCP 查询。只提交公开的 API 名称、文档关键词或 SDK 仓库路径，避免发送 Bot 令牌、原始日志、用户消息和项目私有代码。

| 需要确认什么 | 查询方法 |
| --- | --- |
| 只知道 KOOK 功能或事件名 | 用 `search_docs` 搜关键词。需要整篇指南时，先用 `list_guides` 找到相对路径，再把路径传给 `read_guide` |
| 方法重载、事件参数或返回类型 | 用 `find_api` 搜名称，按需用 `type` 筛选 `Method` 或 `Event`。选中正确的声明类型和重载，将返回的完整 `uid` 原样传给 `get_api` |
| 在派生类上找不到成员 | `get_type_members` 只列出类型直接声明的成员。沿基类或接口继续查，扩展方法按方法名搜索 |
| 缓存是否回源、事件何时触发 | 用 `get_source` 查实现。若结果仅有声明或部分定义，沿调用关系查具体实现，或用 `read_source_file` 读取 SDK 仓库 `src/` 下对应的 `.cs` 文件。内部成员只用于理解行为，应用代码调用公开 API |

例如，核对频道消息事件时，用 `find_api` 查询 `{"query":"MessageReceived","type":"Event"}`。结果也包含私聊事件。将 `Kook.WebSocket.BaseSocketClient.MessageReceived` 传给 `get_api` 的 `uid` 参数，确认频道处理器接收 `SocketMessage`、`SocketGuildUser`、`SocketTextChannel` 并返回 `Task`。私聊单独查 `DirectMessageReceived`。

### 服务不可用或版本不一致时

- **未接入、查询失败或没有命中**时，直接查所装包的 XML 文档、IDE 签名或同版本的 `src/` 和 `samples/`。也可通过[快速参考](https://kooknet.dev/quick_reference/index.html)定位入口，再查 [API 文档](https://kooknet.dev/api/index.html)。单次查询无结果不能证明 SDK 缺少该功能。
- **版本冲突**时，MCP 和文档站反映文档发布时的版本。以目标项目实际引用的程序集和同版本源码为准，选择可用的公开 API 并在目标框架下编译验证。说明影响实现的差异，不为匹配在线示例擅自升级依赖。
- **用户希望接入**时，提供 [配置指南](https://kooknet.dev/guides/mcp/intro.html) 和 Streamable HTTP 地址 `https://mcp.kooknet.dev/`。使用本 Skill 无需配置 MCP。只有用户明确要求配置时才修改其客户端设置。

## 交付前核对

1. 客户端只注册一次所需事件，处理器返回 `Task`。消息入口过滤自身、其他 Bot 和无关消息。依赖后续网关事件或耗时的工作移出回调，保留业务需要的 ID 与输入快照。
2. 把令牌交给已有密钥配置。新示例用 `KOOK_BOT_TOKEN`。无需用户把令牌粘到对话里，日志和报错省略原始载荷、凭据与私人消息。管理操作分别核对操作者、Bot 权限及目标范围。
3. 做实现时构建对应项目，运行相关离线测试。根据功能补足反例，如机器人自己的消息、私聊缺少服务器、无权限、重复点击、缓存为空。只做咨询或审查时按请求提供结论和依据。
4. 实际登录可能影响同一 Bot 的现有连接。仅在用户授权的环境和范围内做联调或发送、编辑消息等操作。说明验证到哪一步，给出仍需在线观察的输入与预期现象。
