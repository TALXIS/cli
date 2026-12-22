# Review questions

A review of a pull request to TALXIS/cli checks its diff against the rules of these documents. The
[pull request check](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#pull-request-check) runs
it on every pull request, and people review the same way.
[Reviewing pull requests](https://github.com/TALXIS/metadata/blob/master/docs/contributing/reviewing-pull-requests.md)
holds what every TALXIS repository shares, and this page adds what the command line needs.

## Example

A pull request delivers a metadata delta to a test environment, to save time. The reviewer writes a finding on that
line: it cites [SYN-1](environments/syncing-with-a-development-environment.md#syn-1) and suggests deploying the whole
solution version. SYN-1 is a DO NOT rule, so the finding fails the check
([PRC-1](https://github.com/TALXIS/metadata/blob/master/docs/contributing/automated-pull-request-review.md#prc-1)).

## Where the rules are

| Document | Holds |
|---|---|
| The topic of the changed code | Its rules, and the behavior of Dataverse and of Microsoft's clients it relies on |
| [Contributing to TALXIS/cli](../../CONTRIBUTING.md) | The rules of the command surface: the names, options and safety of commands |
| [What the reviewer reads](https://github.com/TALXIS/metadata/blob/master/docs/contributing/reviewing-pull-requests.md#what-the-reviewer-reads) | The rules every TALXIS repository shares, read from the default branch of TALXIS/metadata |
| [Gaps](../gaps.md) | What the code still lacks |

## What to check

The reviewer answers the
[questions every repository asks](https://github.com/TALXIS/metadata/blob/master/docs/contributing/reviewing-pull-requests.md#what-to-check),
then each of these that applies to the change:

| Subject | Question | Rules |
|---|---|---|
| Agents | Can an agent with only the command line find it, run it and read its result? | [RUN-1](local-stack/running-the-local-stack.md#run-1), [RUN-8](local-stack/running-the-local-stack.md#run-8), [OUT-1](output-for-agents.md#out-1), [OUT-2](output-for-agents.md#out-2) |
| Dataverse alone | Does a command against an environment still work with nothing but `txc` and a sign-in? Is a development tool closed to a workload that is deployed to Dataverse? | [REQ-1](what-txc-may-require.md#req-1) to [REQ-3](what-txc-may-require.md#req-3) |
| Every way to run | Does a command give the same result in-process and out of process, and run when no local process can be reached? | [RUN-2](local-stack/running-the-local-stack.md#run-2) to [RUN-4](local-stack/running-the-local-stack.md#run-4) |
| One process | Can two calls, or a project's familiar command, start a second process for one folder? | [RUN-5](local-stack/running-the-local-stack.md#run-5), [RUN-7](local-stack/running-the-local-stack.md#run-7), [RUN-9](local-stack/running-the-local-stack.md#run-9), [INS-2](local-stack/parallel-instances-and-ports.md#ins-2) |
| Local | Does a local environment still start offline, with no account, within its budget? | [LPR-2](local-stack/what-the-local-process-holds.md#lpr-2), [LPR-3](local-stack/what-the-local-process-holds.md#lpr-3), [Performance](local-stack/performance.md#rules) |
| Addresses | Does it listen on a fixed port, need an administrator, or forward a request off the machine? | [Parallel instances and ports](local-stack/parallel-instances-and-ports.md#rules) |
| Other users | Can another user of the machine reach an endpoint it opens, or read what it fetched? | [LPR-4](local-stack/what-the-local-process-holds.md#lpr-4), [LST-5](local-stack/where-local-state-lives.md#lst-5) |
| What keeps running | Does a process or a watcher stay in memory when nobody uses it? | [RUN-10](local-stack/running-the-local-stack.md#run-10), [RUN-11](local-stack/running-the-local-stack.md#run-11), [WCP-2](local-stack/watching-code-projects.md#wcp-2) |
| Current files | Can a request be answered on older content than the files on disk? | [Following workspace files](local-stack/following-workspace-files.md#rules) |
| Same metadata as the build | Does every workspace it loads pass through the build's kernel steps? | [LDW-1](loading-a-workspace.md#ldw-1) |
| State | Does it write state into the repository, or mix the state of two accounts, environments or branches? | [Where local state lives](local-stack/where-local-state-lives.md#rules) |
| Unsaved work | Can it overwrite an unsaved buffer of an editor or a file with uncommitted changes? | [LSR-1](language-server-process.md#lsr-1), [LSR-4](language-server-process.md#lsr-4), [SYN-4](environments/syncing-with-a-development-environment.md#syn-4) |
| Environments | Does it change an environment in a way that its deployment stage doesn't allow, or show metadata to a caller who may not read it? | [Syncing](environments/syncing-with-a-development-environment.md#rules), [Publishing metadata snapshots](environments/publishing-metadata-snapshots.md#rules) |
| Telemetry | Does a blocked telemetry endpoint leave the output and the exit code as they are, and do traces go only to an endpoint that the developer set? | [TEL-1](usage-telemetry.md#tel-1), [TEL-2](usage-telemetry.md#tel-2), [DBG-1](local-stack/debugging-and-tracing.md#dbg-1) |
| Kernel | Does it read a solution file, or sign in to Dataverse, with code of its own? | [PR-11](https://github.com/TALXIS/metadata/blob/master/docs/design/principles.md#pr-11), [DVA-1](https://github.com/TALXIS/metadata/blob/master/docs/design/libraries/dataverse-access-library.md#dva-1) |
| Scope | Does it belong in the kernel, the build SDK, the templates, the backend or the frontend instead? | [TALXIS repositories](https://github.com/TALXIS/metadata/blob/master/docs/platform/repositories.md) |

## Related

- [Reviewing pull requests](https://github.com/TALXIS/metadata/blob/master/docs/contributing/reviewing-pull-requests.md):
  the procedure every TALXIS repository shares
- [Purpose](purpose.md): what the command line is for, and what it leaves to other repositories
- [Roadmap](../roadmap.md): the milestones a pull request serves
