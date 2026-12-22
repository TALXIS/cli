# Output for agents

A coding agent often has nothing but the command line, and works from what it prints
([RUN-1](local-stack/running-the-local-stack.md#run-1)). This page says what an agent learns from that output.

## How it works

The kernel describes as data what a tool can offer, such as the workspace edits
([PR-16](https://github.com/TALXIS/metadata/blob/master/docs/design/principles.md#pr-16),
[WE-1](https://github.com/TALXIS/metadata/blob/master/docs/design/changing/workspace-edits.md#we-1)). The command line
lists them beside its commands. The [output contract](../output-contract.md) gives the streams, the formats and the exit
codes of every command.

## Rules

- <a id="out-1"></a>OUT-1 DO let an agent learn from the command line's output which commands and workspace edits exist
  and what each does
- <a id="out-2"></a>OUT-2 DO return each diagnostic in the result of a command, with its code, file, position and
  message, through the MCP server too. An agent can't act on a count

## Related

- [MCP server](../architecture.md#mcp-server--progressive-disclosure): how an agent finds a command through MCP

- [Running the local stack](local-stack/running-the-local-stack.md#acceptance): the scenario of an agent with only the
  command line, and the JSON output of the stack's commands ([RUN-8](local-stack/running-the-local-stack.md#run-8))
- [Workspace edits](https://github.com/TALXIS/metadata/blob/master/docs/design/changing/workspace-edits.md): what the
  kernel can change, described as data
- [Language server process](language-server-process.md): the diagnostics and workspace edits an agent gets after each
  edit
