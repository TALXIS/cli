# Deploying solutions and PD packages

The command line deploys a solution or a
[PD package](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#pd-package) to an
[environment](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#environment). It sends a local
environment the same requests as a Dataverse environment ([RUN-1](../local-stack/running-the-local-stack.md#run-1)).

## How it works

### Requests for a solution

The TALXIS command line sends these requests:

| Operation | Requests |
|---|---|
| Import | A query on `solution`, `StageSolution`, then `StageAndUpgradeAsync` or `ImportSolutionAsync`. With `--wait`, then reads of `asyncoperation` until it completes |
| Reading the result, `txc environment deployment get` | Queries on `msdyn_solutionhistory`, `packagehistory` and, by the id of a queued import, `asyncoperation`. With `--full`, then `importjob` and `RetrieveFormattedImportJobResults` |
| Uninstall | A query on `solution`, then a delete of the `solution` record |

### PD packages

The command line runs Package Deployer, and with it the code of the PD package. To import a
[PD package nupkg](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#pd-package-nupkg), the
command line downloads it from NuGet and runs Package Deployer on it. Package Deployer sends requests of its own.

What Package Deployer decides for each solution, and in which order, is in the kernel
([SM-3](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/solution-messages.md#sm-3)). A
[metadata-only solution nupkg](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#metadata-only-solution-nupkg)
is never installed
([SN-3](https://github.com/TALXIS/metadata/blob/master/docs/design/workspace/solution-nupkgs.md#sn-3)).

## Related

- [Solution messages](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/solution-messages.md):
  the requests of an import or an uninstall, their results and refusals
- [Solution operations](https://github.com/TALXIS/metadata/blob/master/docs/design/changing/solution-operations.md):
  what an import does to an environment
- [Parallel instances and ports](../local-stack/parallel-instances-and-ports.md): how Package Deployer reaches a local
  environment
- [Syncing with a development environment](syncing-with-a-development-environment.md): the import of only what changed
