# Running the local stack

The local stack runs a workload on one machine while people and coding agents change it, whether the workload is
deployed to Dataverse or to the TALXIS runtime. They start it, ask it for its state and stop it through the command
line. Work against a Dataverse environment alone never needs it.

## How it works

### The entry point

For people and coding agents, the command line is the entry point ([RUN-1](#run-1)). A
[local environment](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#local-environment) runs in
a [local process](what-the-local-process-holds.md). That process also keeps the workspace loaded between commands, and
follows its files ([following workspace files](following-workspace-files.md)).

A command runs in one of three ways:

| Way | Where the work runs |
|---|---|
| In-process | In `txc` itself |
| Out of process, in the foreground | In the local process, while `txc` blocks until the process ends |
| Out of process, in the background | In the local process, which keeps running after `txc` returns |

Whichever way a command runs, Package Deployer and the Configuration Migration tool run in a child process of `txc` that
ends with it. Their assemblies change how a process loads assemblies, so the local process never loads them.

An editor, such as VS Code, reaches the kernel through the
[language server](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/language-server.md).

### The development loop

The local process runs the local stack: the local environment, the
[local host](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#local-host) and a watcher for each
code project in use
([build output](https://github.com/TALXIS/metadata/blob/master/docs/design/versions/compiled-content.md#build-output)).

People and agents run the stack through the command line, in the foreground or in the background ([RUN-6](#run-6)). They
ask it for status, logs and traces, wait for it and stop it ([RUN-8](#run-8)). The command typed first in a project
reaches the same stack: `npm run dev` for JavaScript, `dotnet run` or F5 for .NET ([RUN-9](#run-9)).

## Rules

- <a id="run-1"></a>RUN-1 DO make the command line the entry point: let it start, stop and restore the local process,
  and run environment operations against it as against Dataverse. A coding agent often has nothing else
- <a id="run-2"></a>RUN-2 DO give a command the same result in-process and out of process, in the foreground or the
  background. A check that passes one way and fails another can't be trusted
- <a id="run-3"></a>RUN-3 DO run a command in-process when no local process can be reached. A command then never fails
  for want of a process
- <a id="run-4"></a>RUN-4 DO check the package version of the local process on connect, and treat another
  package version as a process that can't be reached. Its results could differ from the command line's
- <a id="run-5"></a>RUN-5 DO start the local process of an [instance](parallel-instances-and-ports.md) under a launch
  lock, so that parallel calls for it start one process
- <a id="run-6"></a>RUN-6 DO let the command line keep the local stack in the foreground, or run it in the background.
  An agent kills a command that holds its terminal
- <a id="run-7"></a>RUN-7 DO make starting in the background idempotent: where the local stack already runs, report its
  address, logs and process id, and start nothing. An agent starts a second server when nothing tells it one runs
- <a id="run-8"></a>RUN-8 DO give status, logs, traces, wait and stop commands, each with JSON output, and the same
  through the command line's MCP server. Their names and their place in the command tree follow the command line's rules
  for its command surface ([contributing to TALXIS/cli](../../../CONTRIBUTING.md)). An agent reads output, not a
  dashboard
- <a id="run-9"></a>RUN-9 DO let a start from a project's familiar command, such as `npm run dev` or F5, start or join
  the local stack through the launch lock. A second server would follow the same files
- <a id="run-10"></a>RUN-10 DO end a local process when it has been idle for a set time. A process that an agent started
  in the background is otherwise left running
- <a id="run-11"></a>RUN-11 DO end a local process when its memory passes a ceiling. Commands still run in-process
  ([RUN-3](#run-3))
- <a id="run-12"></a>RUN-12 DO start a background local process with output streams of its own, outside the process tree
  of the call that starts it. The MCP server otherwise waits for its output until it ends, and kills it with a cancelled
  call

## Acceptance

- An agent with only the command line learns from its output which workspace edits apply to `sd_ticket` and how to build
  the [support desk](https://github.com/TALXIS/metadata/blob/master/docs/design/purpose.md#example)
- `txc workspace validate` reports the same diagnostics in-process, with no local process, and against a local process
- The acceptance tests of the support desk pass against a local process with the results they have in process
- Two `txc` calls that start the local process of one folder at the same time start one process
- `npm run dev` in the project of a code component of the support desk joins the local stack started in the background

## Related

- [What the local process holds](what-the-local-process-holds.md): what it loads, and who can reach it
- [Parallel instances and ports](parallel-instances-and-ports.md): several local stacks on one machine
- [Watching code projects](watching-code-projects.md): the watchers of the local stack
- [Following workspace files](following-workspace-files.md): how the local process keeps its workspace current
- [Debugging and tracing](debugging-and-tracing.md#dbg-1): viewers and debuggers beside the stack
- [Where local state lives](where-local-state-lives.md): what outlives the local process
- [Language server process](../language-server-process.md): what an editor connects to
- [Command line and build](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/command-line-and-build.md):
  what the command line takes from the kernel
- [Building code projects](https://github.com/TALXIS/metadata/blob/master/docs/platform/local-development/building-code-projects.md):
  the familiar commands of a project, which call the command line
