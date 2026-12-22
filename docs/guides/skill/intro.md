---
uid: Guides.Skill.Intro
title: Bot 开发 Skill
---

# Bot 开发 Skill

[`kook-net-bot`](https://github.com/gehongyan/Kook.Net/tree/master/skills/kook-net-bot)
是一个供 AI 编程工具使用的 [Agent Skill](https://agentskills.io/specification)。
它提供控制台 Bot 模板和专题指南，帮助 AI 根据项目现有的 Kook.Net 版本与代码结构实现命令、卡片交互、权限管理和语音推流等功能。

Skill 可以独立使用。需要在线核对 API 签名、实现源码和指南时，可搭配[文档 MCP 服务](../mcp/intro.md)。
安装 Skill 和查询文档都不需要 Bot 令牌。Bot 项目本身仍需[安装 Kook.Net](../getting_started/installing.md)。

## 安装

以下三种安装方式任选其一。团队可以将项目级安装的文件纳入版本控制，随代码一起审查更新。

### GitHub CLI（推荐）

在**自己的 Bot 项目 Git 仓库**中运行 [`gh skill install`](https://cli.github.com/manual/gh_skill_install)，
按提示选择 AI 工具。此方式无需 Node.js。如果 `gh` 无法识别 `skill` 子命令，请先[更新 GitHub CLI](https://cli.github.com/)。

```shell
gh skill install gehongyan/Kook.Net kook-net-bot@master
```

- `@master` 指定从仓库的 `master` 分支安装。省略版本时，GitHub CLI 优先选择最新的带标签发行版。若该发行版尚未包含 Skill，请保留 `@master`。
- 默认安装到当前项目。要在个人的多个项目中使用，可加 `--scope user`。
- 要直接指定工具，可加 `--agent codex`、`--agent claude-code` 或 `--agent github-copilot`。

例如，将 Skill 安装到 Claude Code 的个人目录时，可以执行以下命令。

```shell
gh skill install gehongyan/Kook.Net kook-net-bot@master --agent claude-code --scope user
```

安装前可用 `gh skill preview gehongyan/Kook.Net kook-net-bot@master` 查看内容，安装后可用 `gh skill list` 确认安装位置。

### Skills CLI

如果已使用 Node.js，也可以在 Bot 项目根目录中运行 [Skills CLI](https://github.com/vercel-labs/skills)。

```shell
npx skills add gehongyan/Kook.Net --skill kook-net-bot
```

例如，只为当前项目的 Codex 安装时，在命令后加 `-a codex`。需要在个人的多个项目中使用时，可加 `-g`。

### 手动复制目录

从 Kook.Net 仓库复制完整的 [`skills/kook-net-bot`](https://github.com/gehongyan/Kook.Net/tree/master/skills/kook-net-bot)
文件夹，按所用工具和安装范围选择下表中的一个目标目录。

| 工具 | 当前项目下的目录 | 个人目录 | 显式调用 |
| --- | --- | --- | --- |
| [Codex](https://developers.openai.com/codex/skills/) | `.agents/skills/kook-net-bot/` | `~/.agents/skills/kook-net-bot/` | `$kook-net-bot` |
| [Claude Code](https://code.claude.com/docs/en/skills) | `.claude/skills/kook-net-bot/` | `~/.claude/skills/kook-net-bot/` | `/kook-net-bot` |

确认目标目录内直接包含 `SKILL.md`、`references/`、`assets/` 和 `agents/`。
若工具未发现 Skill，先检查是否多嵌套了一层 `kook-net-bot` 目录，再重新打开项目。
其它支持 Agent Skills 的工具可按其文档指定目录。若工具仅支持引用文件，可让它先读 `SKILL.md`，再根据相对路径读取相关专题。

## 试用

在 Codex 中输入以下请求即可试用。使用其它工具时，请换成对应的调用方式。

```text
$kook-net-bot 请创建一个 .NET 10 控制台 Bot。只响应服务器文字频道内的 !ping，
忽略机器人消息，用环境变量读取令牌。先编译，不连接 KOOK。
```

### [可选] 配合文档 MCP 服务

接入[文档 MCP 服务](../mcp/intro.md)后，可以让 AI 先核实事件签名，再修改 Bot 并验证行为。

```text
$kook-net-bot 请先查看项目引用的 Kook.Net 版本，再用文档 MCP 核对按钮事件的签名。
在现有命令模块中加一个确认卡片，只允许发起者在五分钟内确认一次。
请给出重复点击和未授权点击的测试结果，不向真实频道发送消息。
```

## 更新

| 安装来源 | 如何更新 |
| --- | --- |
| GitHub CLI | 用 `gh skill update kook-net-bot --dry-run` 检查更新。若提示版本已固定，想继续使用 `master` 分支时可重新执行原安装命令。未固定版本时用 [`gh skill update kook-net-bot`](https://cli.github.com/manual/gh_skill_update) 更新 |
| Skills CLI | 用 `npx skills check` 检查更新，用 `npx skills update kook-net-bot` 更新 |
| 手动复制 | 比较仓库与本地的 Skill 目录，保留自己的修改后同步文件 |

更新 Skill 不会更改项目引用的 NuGet 包。维护旧项目时请让 AI 核对实际引用的版本，用项目本身的编译和测试结果验证修改。
