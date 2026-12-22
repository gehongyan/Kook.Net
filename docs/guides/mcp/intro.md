---
uid: Guides.Mcp.Intro
title: 文档 MCP 服务
---

# 文档 MCP 服务

支持 [MCP](https://modelcontextprotocol.io/)（Model Context Protocol）的工具可在线查询 Kook.Net 的 API、
源码和指南。该服务可独立使用，也可配合 [Bot 开发 Skill](../skill/intro.md) 编写或调试机器人。

服务随文档站发布，使用 Streamable HTTP 协议。请将下列地址配置到您的 AI 客户端。

```
https://mcp.kooknet.dev/
```

## 工具

查询文档无需 Bot 令牌。请使用公开的 API 名称和文档关键词，避免提交密钥、原始日志或私有代码。

| 工具 | 作用 |
| --- | --- |
| `search_docs` | 在整个文档站中全文检索，按关键字找 API 或指南。 |
| `find_api` | 按名称模糊查找 API 条目，返回候选的 uid 与完全限定名。 |
| `get_api` | 按 uid 精确获取类型或成员的签名、摘要、参数与返回值。 |
| `get_type_members` | 列出某个类型的直接成员（方法、属性、事件、字段等）。 |
| `get_source` | 按 uid 返回类型或成员定义处的源码片段。 |
| `read_source_file` | 按仓库相对路径读取 `src/` 下的 `.cs` 文件。 |
| `list_guides` | 列出指南、速查手册、示例说明与更新日志等概念文档。 |
| `read_guide` | 读取一篇概念文档的原始内容。 |

配置完成后，可以让 AI 执行一次只读查询，确认工具可用。

```text
请使用 Kook.Net 文档 MCP 的 find_api 搜索 MessageButtonClicked，
用 get_api 获取频道按钮和私聊按钮两个事件的签名，比较参数类型。
```

若要了解实现细节，可让 AI 将查询结果中的 uid 传给 `get_source`。
阅读指南时，可先用 `list_guides` 查找相对路径，再用 `read_guide` 读取原文。

> [!NOTE]
> 该服务提供的源码包含 internal / private 等非公开可访问性的实现细节，
> 方便 AI 理解类库内部行为。开发 Bot 时，请以项目实际引用版本的公开 API 为准。

## 配置

在支持 MCP 的客户端里添加一个 Streamable HTTP 类型的服务器，指向 `https://mcp.kooknet.dev/` 即可。

### GitHub Copilot

用 Copilot CLI 添加：

```bash
copilot mcp add --transport http kook-net-doc https://mcp.kooknet.dev/
```

对应写入配置后的形式为：

```json
{
  "kook-net-doc": {
    "type": "http",
    "url": "https://mcp.kooknet.dev/",
    "tools": ["*"]
  }
}
```

### Claude Code

用 Claude Code CLI 添加远程服务器：

```bash
claude mcp add --transport http kook-net-doc https://mcp.kooknet.dev/
```

添加后可用 `claude mcp list` 查看，或在会话中用 `/mcp` 查看服务器状态与工具。

### Cursor

在项目的 `.cursor/mcp.json`（或全局 `~/.cursor/mcp.json`）中配置：

```json
{
  "mcpServers": {
    "kook-net-doc": {
      "url": "https://mcp.kooknet.dev/"
    }
  }
}
```

配置后在 Cursor 设置的 MCP 面板中可看到该服务器及其工具。

### Visual Studio Code

在工作区的 `.vscode/mcp.json` 中配置（顶层键为 `servers`，远程服务器用 `type: http`）：

```json
{
  "servers": {
    "kook-net-doc": {
      "type": "http",
      "url": "https://mcp.kooknet.dev/"
    }
  }
}
```

也可用命令面板的 **MCP: Add Server** 交互添加。启用后在 Agent 模式下即可调用其工具。

### Kiro

用 Kiro CLI 添加：

```bash
kiro-cli mcp add --name kook-net-doc --url https://mcp.kooknet.dev/
```

默认写入全局配置（`~/.kiro/settings/mcp.json`）；加 `--scope workspace` 则只写入当前工作区（`.kiro/settings/mcp.json`）。
也可直接编辑配置文件：

```json
{
  "mcpServers": {
    "kook-net-doc": {
      "url": "https://mcp.kooknet.dev/"
    }
  }
}
```

### Antigravity

在 Antigravity 的 MCP 配置文件中添加远程服务器：

```json
{
  "mcpServers": {
    "kook-net-doc": {
      "serverUrl": "https://mcp.kooknet.dev/"
    }
  }
}
```

也可在设置的 MCP 面板中添加远程服务器并填入上述地址。

### Windsurf

在 `~/.codeium/windsurf/mcp_config.json` 中添加远程服务器：

```json
{
  "mcpServers": {
    "kook-net-doc": {
      "serverUrl": "https://mcp.kooknet.dev/"
    }
  }
}
```

Windsurf 的远程服务器使用 `serverUrl` 字段。

### Codex

在 [Codex 的配置文件](https://developers.openai.com/codex/mcp/) `~/.codex/config.toml` 中添加远程服务器。

```toml
[mcp_servers.kook-net-doc]
url = "https://mcp.kooknet.dev/"
```

### Gemini CLI

在 `~/.gemini/settings.json`（或项目内 `.gemini/settings.json`）中添加远程服务器：

```json
{
  "mcpServers": {
    "kook-net-doc": {
      "httpUrl": "https://mcp.kooknet.dev/"
    }
  }
}
```

Gemini CLI 的 Streamable HTTP 服务器使用 `httpUrl` 字段。
