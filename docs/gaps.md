# Gaps

Gaps are what the design asks for and the code doesn't do, by milestone of the [roadmap](roadmap.md). The design
documents carry no status, so this is the one document of the [design](design/README.md) that describes the code as it
is.

Each row links the rule it misses, and doesn't repeat it. The Code column says what the code does instead.
[GAP-1](https://github.com/TALXIS/metadata/blob/master/docs/contributing/design-gaps-and-roadmap.md#gap-1) to
[GAP-4](https://github.com/TALXIS/metadata/blob/master/docs/contributing/design-gaps-and-roadmap.md#gap-4),
[RUL-3](https://github.com/TALXIS/metadata/blob/master/docs/contributing/writing-a-rule.md#rul-3) and
[RUL-4](https://github.com/TALXIS/metadata/blob/master/docs/contributing/writing-a-rule.md#rul-4) are the rules for this
file. An id with G is a row of the kernel's [gaps](https://github.com/TALXIS/metadata/blob/master/docs/gaps.md).

## 1. Metadata from environments

| Id | Design | Code |
|---|---|---|
| T101 | [DVA-1](https://github.com/TALXIS/metadata/blob/master/docs/design/libraries/dataverse-access-library.md#dva-1) | `txc` signs in to Dataverse and talks with it with code of its own, in `TALXIS.CLI.Core.Identity` and `TALXIS.CLI.Platform.Dataverse.Runtime`, and shares it with no other process host |
| T102 | [LST-1](design/local-stack/where-local-state-lives.md#lst-1), [LST-2](design/local-stack/where-local-state-lives.md#lst-2), [LST-4](design/local-stack/where-local-state-lives.md#lst-4), [LST-5](design/local-stack/where-local-state-lives.md#lst-5): captures kept in a temporary folder and filled in when a lookup answers unknown | None. Nothing reads a live environment into a capture ([G204](https://github.com/TALXIS/metadata/blob/master/docs/gaps.md)) or fills one in ([G220](https://github.com/TALXIS/metadata/blob/master/docs/gaps.md)) |
| T103 | [WB-10](https://github.com/TALXIS/metadata/blob/master/docs/design/formats/writing-back.md#wb-10) | `InMemoryChangesetStore` keeps staged changes in `.txc/changeset.json`, in the folder where the command runs |
| T104 | [TEL-1](design/usage-telemetry.md#tel-1) | `Program.cs` returns from the child processes of Package Deployer and the Configuration Migration tool before telemetry starts, so these processes send none. `TxcLeafCommand.RunAsync` opens the span of a command, so `TransformServerStartCliCommand`, which doesn't derive from it, and a call that fails to parse send none either |
| T105 | A NuGet restore of nupkgs ([loading a workspace](design/loading-a-workspace.md#how-it-works)) | `NuGetPackageInstallerService` downloads from `api.nuget.org` alone. It reads no `nuget.config`, no private feed and no local cache |

## 2. Feedback on edit

| Id | Design | Code |
|---|---|---|
| T201 | [LSR-1](design/language-server-process.md#lsr-1) to [LSR-4](design/language-server-process.md#lsr-4) | None. `WorkspaceLanguageServerCliCommand` is a skeleton that throws `NotImplementedException` and that no command lists. The kernel has no language features ([G303](https://github.com/TALXIS/metadata/blob/master/docs/gaps.md)) and no workspace edit ([G304](https://github.com/TALXIS/metadata/blob/master/docs/gaps.md)) |
| T202 | [SYN-4](design/environments/syncing-with-a-development-environment.md#syn-4), [SYN-5](design/environments/syncing-with-a-development-environment.md#syn-5) | `SolutionPullMerge`, which `SolutionPullCliCommand` runs, overwrites the source files, and in each folder that the export holds it deletes the files the export lacks. Nothing looks for uncommitted changes, and the removed files are listed only afterwards. The command is marked `[CliIdempotent]`, not `[CliDestructive]`, so nothing asks before it deletes files |
| T203 | [LST-3](design/local-stack/where-local-state-lives.md#lst-3), [SYN-6](design/environments/syncing-with-a-development-environment.md#syn-6) | None. Nothing delivers a metadata delta to a development environment, or keeps what was delivered ([G302](https://github.com/TALXIS/metadata/blob/master/docs/gaps.md)). `DeploymentPatchCliCommand`, reserved for an incremental push, is a skeleton that no command lists |
| T204 | [FOL-1](design/local-stack/following-workspace-files.md#fol-1) to [FOL-6](design/local-stack/following-workspace-files.md#fol-6): a process host follows the files that change outside it | None. No process host keeps a workspace loaded, and a change is a full reload ([G301](https://github.com/TALXIS/metadata/blob/master/docs/gaps.md), [G310](https://github.com/TALXIS/metadata/blob/master/docs/gaps.md)) |

## 3. Offline loop

| Id | Design | Code |
|---|---|---|
| T301 | [RUN-1](design/local-stack/running-the-local-stack.md#run-1) to [RUN-12](design/local-stack/running-the-local-stack.md#run-12), [LPR-1](design/local-stack/what-the-local-process-holds.md#lpr-1) to [LPR-4](design/local-stack/what-the-local-process-holds.md#lpr-4), [INS-1](design/local-stack/parallel-instances-and-ports.md#ins-1) to [INS-8](design/local-stack/parallel-instances-and-ports.md#ins-8), [WCP-1](design/local-stack/watching-code-projects.md#wcp-1), [WCP-2](design/local-stack/watching-code-projects.md#wcp-2), [DBG-1](design/local-stack/debugging-and-tracing.md#dbg-1), [DBG-5](design/local-stack/debugging-and-tracing.md#dbg-5), [TPF-1](design/local-stack/performance.md#tpf-1): the command line as the entry point to a local environment, in-process or out of process, its development loop and its instances | None. No command starts, stops or restores a local environment |
| T302 | [LDW-1](design/loading-a-workspace.md#ldw-1) | `WorkspaceValidateCliCommand` checks the source files as they are on disk, without the build's changes. The kernel has no build steps ([G410](https://github.com/TALXIS/metadata/blob/master/docs/gaps.md)) |
| T303 | [OUT-1](design/output-for-agents.md#out-1), for workspace edits | None. The kernel describes no workspace edit ([G304](https://github.com/TALXIS/metadata/blob/master/docs/gaps.md)) |
| T304 | [PR-11](https://github.com/TALXIS/metadata/blob/master/docs/design/principles.md#pr-11) | `SolutionImporter` and `SolutionProjectResolver` read `solution.xml` with code of their own, and `DataModelConverterService` reads entities, relationships and option sets. The steps of a pull, such as `SolutionManifestNormalizationStep`, and `FormControlAttachmentService` patch solution files |
| T305 | [OUT-2](design/output-for-agents.md#out-2) | `WorkspaceValidateCliCommand` writes each diagnostic to the log on stderr, without the `Code` of the kernel's `ValidationResult`. The result, and the answer of the MCP server, hold only the counts |
| T306 | [OUT-1](design/output-for-agents.md#out-1), for commands | `--help` lists the commands of one level, as text only. The MCP server lists 10 tools. `GuideHandler` finds the others by asking the client's language model through MCP sampling, and returns an error to a client without it |

## 5. Metadata as a service

| Id | Design | Code |
|---|---|---|
| T501 | [PMS-1](design/environments/publishing-metadata-snapshots.md#pms-1), [PMS-2](design/environments/publishing-metadata-snapshots.md#pms-2) | None. The kernel writes no metadata snapshot ([G602](https://github.com/TALXIS/metadata/blob/master/docs/gaps.md)) |

## 6. Plug-ins

| Id | Design | Code |
|---|---|---|
| T601 | [DBG-3](design/local-stack/debugging-and-tracing.md#dbg-3), [DBG-4](design/local-stack/debugging-and-tracing.md#dbg-4) | None |
