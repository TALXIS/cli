# What the local process holds

The [local process](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#local-process) is what
`txc` starts on a developer's machine for one workspace folder. This page says what it loads, what it adds and who can
reach it.

## Example

In the [support desk](https://github.com/TALXIS/metadata/blob/master/docs/design/purpose.md#example), a developer's
coding agent starts a local process with `txc` in its container.

## How it works

### What it loads

A local process runs in the container of a developer or a coding agent. The command line starts it in the foreground or
the background ([RUN-6](running-the-local-stack.md#run-6)).

| Part | Comes from |
|---|---|
| The [workspace](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#workspace), which stays loaded between commands | The nupkgs of the kernel ([following workspace files](following-workspace-files.md)) |
| One [local environment](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#local-environment) over a folder of its own, with or without a network ([LPR-3](#lpr-3)) | The nupkgs of TALXIS/backend: the [protocol bindings](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#protocol-binding), the pipeline, a storage package, the plug-in worker and code replacement |
| The [local host](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#local-host) | TALXIS/frontend ([hosts](https://github.com/TALXIS/frontend/blob/master/docs/design/hosts/hosts.md)) |
| A watcher for each code project in use | The command that the build SDK names ([watching code projects](watching-code-projects.md)) |

Where no local process can be reached ([RUN-3](running-the-local-stack.md#run-3)), a command on a workspace or a local
environment loads the nupkgs it needs itself and calls the in-process protocol binding. A command against a Dataverse
environment never needs them.

The command line sets what a local environment follows: the saved changes of the workspace
([PUB-2](https://github.com/TALXIS/metadata/blob/master/docs/design/versions/draft-saved-and-published.md#pub-2)).

### What it shows of a workload that runs on Dataverse

The local stack serves every workload, whichever
[runtime](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#runtime) it is deployed to. A
workload that runs on Dataverse with Power Apps meets another server and another UI in production:

| Tried in the local stack | On Dataverse with Power Apps |
|---|---|
| Diagnostics, solution layers, the result of an import | The same. Dataverse's behavior is the kernel's specification |
| Requests, plug-ins and security | The same where the local environment supports the message. It refuses what it doesn't support, and lists it |
| Flows | They run only on Dataverse |
| Forms, views and navigation | Drawn from the same metadata by Unified Interface, with its own controls. Only a control binding to a control of the frontend draws the same control in both ([Unified Interface](https://github.com/TALXIS/frontend/blob/master/docs/design/hosts/unified-interface.md)) |

So the last check of a screen, of a flow and of anything the local environment refused is a delivery to a development
environment ([syncing](../environments/syncing-with-a-development-environment.md)).

### Sign-in

The local process selects the sign-in that accepts any token and acts as one configured user. The SDK for .NET allows
that with a function that returns tokens ([BP20](parallel-instances-and-ports.md#how-dataverse-does-it)).

Open: how [LPR-4](#lpr-4) holds for the instance's port, which takes requests over http on loopback
([INS-4](parallel-instances-and-ports.md#ins-4)). Every user of the machine can reach such a port.

### Sample data

A local environment imports sample records as a
[data package](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#data-package)
([kernel: data packages](https://github.com/TALXIS/metadata/blob/master/docs/design/libraries/data-packages-library.md)).
To seed it with records of a live environment, the command line reads them from there
([DVA-1](https://github.com/TALXIS/metadata/blob/master/docs/design/libraries/dataverse-access-library.md#dva-1),
[SYN-3](../environments/syncing-with-a-development-environment.md#syn-3)).

## Rules

- <a id="lpr-1"></a>LPR-1 DO run the local environment from the backend's nupkgs, and add to it only addresses, sign-in,
  code replacement and the following of the workspace. A test passed on one process host of the backend then holds on
  its others
- <a id="lpr-2"></a>LPR-2 DO run a local environment in one local process, with no account anywhere, and with the
  plug-in worker that the backend's nupkgs start
- <a id="lpr-3"></a>LPR-3 DO run the local process with no network at all: no public DNS name, no download and no
  outbound call when it starts or serves. The exceptions are usage telemetry ([TEL-2](../usage-telemetry.md#tel-2)),
  traces to an endpoint that is set ([DBG-1](debugging-and-tracing.md#dbg-1)), the fetch for a capture
  ([LST-4](where-local-state-lives.md#lst-4)) and the records of a
  [virtual entity](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#virtual-entity). It runs
  without each of them. A machine without network access is a supported place to develop
- <a id="lpr-4"></a>LPR-4 DO put the command line's calls and the development update channel, which swaps rebuilt
  plug-in assemblies, on endpoints only the user of the local process can reach. Another user of the machine could
  otherwise work in this user's workspace and environment, or inject code

## Acceptance

- With no network, the local host renders the support desk from the source files of its solutions on disk, served by a
  local environment

## Related

- [Running the local stack](running-the-local-stack.md): how the local process starts and ends
- [Parallel instances and ports](parallel-instances-and-ports.md): the addresses it adds
- [Performance](performance.md): how fast it starts, and the memory it keeps
- [Loading a workspace](../loading-a-workspace.md): what is resolved before the workspace loads
- [From an edit to the screen](https://github.com/TALXIS/metadata/blob/master/docs/platform/local-development/from-edit-to-screen.md):
  what a running environment does with a change
- TALXIS/backend: the nupkgs that the local process loads
