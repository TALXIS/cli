# Purpose

`txc`, the TALXIS command line, is the entry point for people and coding agents who build a Dataverse
[workload](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#workload) from source files
([RUN-1](local-stack/running-the-local-stack.md#run-1)). They change and check the source files with it, run the
workload on one machine, and bring it to environments and back.

## Example

In the [support desk](https://github.com/TALXIS/metadata/blob/master/docs/design/purpose.md#example), a coding agent
works in a container with no network:

| The coding agent | `txc` |
|---|---|
| Adds the attribute `sd_priority` to the entity `sd_ticket` | Runs the kernel's workspace edit as a `txc workspace` command |
| Checks the workload | Prints the kernel's diagnostics |
| Starts a local environment for the task | Starts one local process for the folder, with no account |
| Finishes the task | Leaves nothing of the local environment behind once its folder is deleted |

## How it works

| What the command line does | Page |
|---|---|
| Runs the [local stack](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#local-stack) in a [local process](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#local-process), one for each workspace folder | [Running the local stack](local-stack/running-the-local-stack.md) |
| Loads a workspace, runs workspace edits and validation rules, and prints diagnostics | [Loading a workspace](loading-a-workspace.md) |
| Signs in to environments | [Profiles and authentication](../profiles-and-authentication.md) |
| Deploys to environments, and syncs with a development environment | [Deploying solutions and PD packages](environments/deploying-solutions-and-pd-packages.md), [Syncing with a development environment](environments/syncing-with-a-development-environment.md) |
| Runs the language server's process | [Language server process](language-server-process.md) |
| Reads, writes and migrates records | [Data plane](../data-plane.md), [Configuration migration](../configuration-migration.md) |
| Offers its commands to coding agents through an MCP server | [MCP server](../architecture.md#mcp-server--progressive-disclosure) |

## Out of scope

The command line takes everything about solutions from the kernel in TALXIS/metadata
([command line and build](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/command-line-and-build.md)).
The build SDK builds, validates and packs solution projects. The templates that `txc workspace` commands run come from
TALXIS/templates. TALXIS/backend answers the requests of a local environment, and TALXIS/frontend draws the screens. An
editor extension has a repository of its own. The page
[TALXIS repositories](https://github.com/TALXIS/metadata/blob/master/docs/platform/repositories.md) names what each
repository owns.

## Related

- [Design index](README.md): every topic of the command line's design
- [Roadmap](../roadmap.md): the order of work
