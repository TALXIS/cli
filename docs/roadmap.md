# Roadmap

The roadmap gives the order of the command line's milestones. Each milestone lists the topics of the
[design](design/README.md) it reaches and the part of each topic it adds. It also names what it needs from other
repositories. A milestone is done when the Acceptance scenarios of those parts hold.

The roadmap carries no dates and no status. What the code still lacks is in [Gaps](gaps.md), by milestone; work in
flight is in the issue tracker.

Each milestone starts with a thin slice
([GAP-5](https://github.com/TALXIS/metadata/blob/master/docs/contributing/design-gaps-and-roadmap.md#gap-5)).

## 1. Metadata from environments

A capture of an environment stays on the machine, outside the repository, and a workspace can use it offline.

| Needs | From |
|---|---|
| [Captures of environments](https://github.com/TALXIS/metadata/blob/master/docs/design/workspace/captures-of-environments.md) and the [Dataverse access library](https://github.com/TALXIS/metadata/blob/master/docs/design/libraries/dataverse-access-library.md) | The kernel |

| Topic | Part this milestone adds |
|---|---|
| [Where local state lives](design/local-stack/where-local-state-lives.md) | What is fetched from environments |
| [Loading a workspace](design/loading-a-workspace.md) | Nupkgs, sign-in and the environment, resolved before a load |
| [What `txc` may require](design/what-txc-may-require.md) | All |
| [Usage telemetry](design/usage-telemetry.md) | All |

## 2. Feedback on edit

The language server process is the first process host that runs the whole path from a change to its diagnostics.

| Needs | From |
|---|---|
| The [language features](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/language-server.md), [metadata versions](https://github.com/TALXIS/metadata/blob/master/docs/design/versions/metadata-versions.md), [workspace edits](https://github.com/TALXIS/metadata/blob/master/docs/design/changing/workspace-edits.md) as text edits, and [delta solutions](https://github.com/TALXIS/metadata/blob/master/docs/design/changing/delta-solutions.md) | The kernel |

| Topic | Part this milestone adds |
|---|---|
| [Language server process](design/language-server-process.md) | All |
| [Syncing with a development environment](design/environments/syncing-with-a-development-environment.md) | All |
| [Where local state lives](design/local-stack/where-local-state-lives.md) | The solution state of a development environment |
| [Following workspace files](design/local-stack/following-workspace-files.md) | All |

## 3. Offline loop

A workload is built or changed, checked, run and clicked through on one machine with no network. The thin slice is a
local process that starts empty, takes a solution as a Dataverse environment does, and reports the metadata that
results. It stores no business data.

| Needs | From |
|---|---|
| The workspace, the [build steps](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/build-steps.md), and the API packages of the [metadata API](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/metadata-api.md) and the [solution messages](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/solution-messages.md) | The kernel |
| The nupkgs of a local environment that takes solutions, then those of its data API | TALXIS/backend |
| The rendering of declarations, the [local host](https://github.com/TALXIS/frontend/blob/master/docs/design/hosts/hosts.md), which in turn needs the local process of this milestone, and data providers for the backend | TALXIS/frontend |
| The watch or build command and the output folder of each code project ([building code projects](https://github.com/TALXIS/metadata/blob/master/docs/platform/local-development/building-code-projects.md)) | TALXIS/sdk |

| Topic | Part this milestone adds |
|---|---|
| [Running the local stack](design/local-stack/running-the-local-stack.md) | All |
| [What the local process holds](design/local-stack/what-the-local-process-holds.md) | All |
| [Parallel instances and ports](design/local-stack/parallel-instances-and-ports.md) | All but the import of a PD package |
| [Watching code projects](design/local-stack/watching-code-projects.md) | All |
| [Debugging and tracing](design/local-stack/debugging-and-tracing.md) | All but plug-ins |
| [Performance](design/local-stack/performance.md) | All |
| [Loading a workspace](design/loading-a-workspace.md) | The build's kernel steps |
| [Output for agents](design/output-for-agents.md) | All |
| [Deploying solutions and PD packages](design/environments/deploying-solutions-and-pd-packages.md) | Import and uninstall of a solution zip in a local environment |

## 4. Deployment rehearsal

A deployment is tried on a local environment before it reaches Dataverse.

| Needs | From |
|---|---|
| Every [solution operation](https://github.com/TALXIS/metadata/blob/master/docs/design/changing/solution-operations.md) | The kernel |
| PD packages in a local environment | TALXIS/backend |

| Topic | Part this milestone adds |
|---|---|
| [Parallel instances and ports](design/local-stack/parallel-instances-and-ports.md) | The import of a PD package on a machine with no network |
| [Deploying solutions and PD packages](design/environments/deploying-solutions-and-pd-packages.md) | PD packages in a local environment |

## 5. Metadata as a service

A deployment uploads metadata snapshots, which the frontend reads with the kernel in the browser.

| Needs | From |
|---|---|
| [Metadata snapshots](https://github.com/TALXIS/metadata/blob/master/docs/design/formats/metadata-snapshots.md) | The kernel |

| Topic | Part this milestone adds |
|---|---|
| [Publishing metadata snapshots](design/environments/publishing-metadata-snapshots.md) | All |

## 6. Plug-ins

A plug-in is debugged on one machine, also from an execution that failed in a hosted environment.

| Needs | From |
|---|---|
| The plug-in worker and the replay files | TALXIS/backend |

| Topic | Part this milestone adds |
|---|---|
| [Debugging and tracing](design/local-stack/debugging-and-tracing.md) | Plug-ins |
