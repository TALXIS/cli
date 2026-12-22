# Command line design documents

The design documents of TALXIS/cli describe where `txc`, the TALXIS command line, will end up. The code converges on
them, and a review of every pull request checks the change against their rules
([Review questions](review-questions.md)).

`txc` is used against Dataverse alone, without source files, a local process or another TALXIS repository, and stays so.
These pages design what comes beside that: work with source files, the local stack, and what both send to environments.
Start with [Purpose](purpose.md) for who needs which part. The commands against Dataverse are described in the pages
[beside this folder](../).

Each topic answers one question under the
[topic headings](https://github.com/TALXIS/metadata/blob/master/docs/contributing/writing-a-page.md#topic-headings).
Each rule has an anchor that a review comment cites, such as [RUN-3](local-stack/running-the-local-stack.md#run-3). The
documents are written as the kernel's
[Writing documents](https://github.com/TALXIS/metadata/blob/master/docs/contributing/README.md#writing-documents) says.
Where they overlap with the kernel's, the kernel's documents take precedence
([CN-39](https://github.com/TALXIS/metadata/blob/master/docs/contributing/working-across-repositories.md#cn-39)).

The documents describe the target, never the code as it is. What the code still lacks is in [Gaps](../gaps.md), and the
order of work is in [Roadmap](../roadmap.md). The rules of the command surface are in
[Contributing](../../CONTRIBUTING.md). The pages beside this folder, such as the
[output contract](../output-contract.md), describe the commands that exist.

## Start here

| Page | Covers |
|---|---|
| [Purpose](purpose.md) | What the command line is for, and what it leaves to other repositories |
| [Review questions](review-questions.md) | The questions a review of a pull request to TALXIS/cli asks, beside those every repository asks |
| [TALXIS repositories](https://github.com/TALXIS/metadata/blob/master/docs/platform/repositories.md) | What each repository owns |
| [Glossary](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md) | The terms of every repository |

## Every command

What holds for the commands of `txc` in general, and for those that work on source files.

| Page | Holds |
|---|---|
| [What `txc` may require](what-txc-may-require.md) | What a command needs from someone with only a Dataverse environment, and from a team with source files |
| [Loading a workspace](loading-a-workspace.md) | What is resolved before a load, and the build steps that run on every workspace |
| [Output for agents](output-for-agents.md) | How an agent learns which commands and workspace edits exist |
| [Usage telemetry](usage-telemetry.md) | What `txc` reports about its use, and what a blocked network must not change |
| [Language server process](language-server-process.md) | The process an editor connects to, and how it hands over a workspace edit |

## Environments

What the command line sends to an environment and fetches from it.

| Page | Holds |
|---|---|
| [Deploying solutions and PD packages](environments/deploying-solutions-and-pd-packages.md) | The requests of an import and an uninstall, and how Package Deployer runs |
| [Syncing with a development environment](environments/syncing-with-a-development-environment.md) | Delivering only what changed, and pulling the environment's state back |
| [Publishing metadata snapshots](environments/publishing-metadata-snapshots.md) | Uploading a metadata snapshot, and who may read it |

## Local stack

What runs a workload on one machine while a team changes it, whichever runtime the workload is deployed to.

| Page | Holds |
|---|---|
| [Running the local stack](local-stack/running-the-local-stack.md) | How the local process is started, asked, stopped and ended, and how a command runs without it |
| [What the local process holds](local-stack/what-the-local-process-holds.md) | What it loads, what it adds and who can reach it |
| [Parallel instances and ports](local-stack/parallel-instances-and-ports.md) | Several local stacks on one machine, and how a client reaches each |
| [Where local state lives](local-stack/where-local-state-lives.md) | What is kept on the machine between runs, and where |
| [Following workspace files](local-stack/following-workspace-files.md) | How a changed file is noticed, and when a request may be answered |
| [Watching code projects](local-stack/watching-code-projects.md) | The watchers that keep the output of code projects current |
| [Debugging and tracing](local-stack/debugging-and-tracing.md) | What a trace viewer and a debugger get from the local process |
| [Performance](local-stack/performance.md) | The budgets for the start and the idle memory of a local environment |
