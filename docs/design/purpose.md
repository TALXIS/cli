# Purpose

`txc`, the TALXIS command line, works against Dataverse environments, and with the source files of a Dataverse
[workload](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#workload). People and coding agents
manage environments with it. Those who build a workload from source files also change and check them, run the workload
on one machine, and bring it to environments and back ([RUN-1](local-stack/running-the-local-stack.md#run-1)).

## Who uses it

Whether someone has source files, and which
[runtime](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#runtime) a workload is deployed to,
are two separate choices:

| User | Gets from `txc` |
|---|---|
| Someone with a Dataverse environment and no source files | The commands for environments: solutions, schema, records, settings, users and roles. They need no workspace, no local process and nothing to install beside `txc` |
| A team whose workload runs on Dataverse with Power Apps | The same, and every development tool: workspace edits, validation, the language server, deliveries, pulls and the local stack |
| A team whose workload runs on the TALXIS runtime | The same tools, and the upload of metadata snapshots |

## Example

The team of the [support desk](https://github.com/TALXIS/metadata/blob/master/docs/design/purpose.md#example) deploys it
to Dataverse with Power Apps. A coding agent works in a container, such as
[AgentBox](https://github.com/TALXIS/agentbox), and needs no Dataverse environment until the pull request is merged:

| Step | Where | `txc` |
|---|---|---|
| The coding agent adds the attribute `sd_priority` to the entity `sd_ticket` and checks the workload | The container | Runs the kernel's workspace edit as a `txc workspace` command, and prints the kernel's diagnostics |
| It runs the workload and tests it | The container | Starts one local process for the folder, with no account and no network. It leaves nothing of the local environment behind once its folder is deleted |
| A person reviews and merges the pull request | The repository | Isn't needed |
| Continuous integration deploys the solution | A Dataverse environment | Signs in, imports the solution and reports the result. It starts no local process |
| A support engineer opens the form | Power Apps | Isn't needed: Unified Interface draws it |

## How it works

| What the command line does | Page |
|---|---|
| Signs in to environments and tenants | [Profiles and authentication](../profiles-and-authentication.md) |
| Works against environments: solutions, schema, records, settings, users and roles | [Schema management](../schema-management.md), [Data plane](../data-plane.md), [Configuration migration](../configuration-migration.md), [Environment lifecycle](../environment-lifecycle.md) |
| Deploys to environments, and syncs with a development environment | [Deploying solutions and PD packages](environments/deploying-solutions-and-pd-packages.md), [Syncing with a development environment](environments/syncing-with-a-development-environment.md) |
| Loads a workspace, runs workspace edits and validation rules, and prints diagnostics | [Loading a workspace](loading-a-workspace.md) |
| Runs the language server's process | [Language server process](language-server-process.md) |
| Runs the [local stack](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#local-stack) in a [local process](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#local-process), one for each workspace folder | [Running the local stack](local-stack/running-the-local-stack.md) |
| Offers its commands to coding agents through an MCP server | [MCP server](../architecture.md#mcp-server--progressive-disclosure) |

## Out of scope

The command line takes what solution files mean from the kernel in TALXIS/metadata
([command line and build](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/command-line-and-build.md)).
The build SDK builds, validates and packs solution projects. The templates that `txc workspace` commands run come from
TALXIS/templates. TALXIS/backend answers the requests of a local environment, and TALXIS/frontend draws the screens of
the local host. In a Dataverse environment, Dataverse and Unified Interface do. An editor extension has a repository of
its own. The page [TALXIS repositories](https://github.com/TALXIS/metadata/blob/master/docs/platform/repositories.md)
names what each repository owns.

## Related

- [Design index](README.md): every topic of the command line's design
- [Roadmap](../roadmap.md): the order of work
