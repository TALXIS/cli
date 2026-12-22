# Performance

A local environment starts within a second, and takes little memory while nobody uses it. Budgets in numbers, each
checked by a test, keep it so.

## Example

A coding agent starts a local environment of the
[support desk](https://github.com/TALXIS/metadata/blob/master/docs/design/purpose.md#example). The process is ready in
under 1 s.

## How it works

### Budgets

| What | Budget |
|---|---|
| Start of an empty local environment | Under 1 s |
| Memory of an idle local environment | Under 200 MB |

The local process holds the kernel's workspace too, so both budgets cover more than the environment.

## Rules

- <a id="tpf-1"></a>TPF-1 DO meet every budget of [Budgets](#budgets), each checked by a test in continuous integration

## Acceptance

- With no network, a local environment starts within its budget

## Related

- [What the local process holds](what-the-local-process-holds.md): what starts, and what stays in memory
- [Running the local stack](running-the-local-stack.md#rules): when an idle local process ends
- [Budget of the whole path](https://github.com/TALXIS/metadata/blob/master/docs/platform/local-development/from-edit-to-screen.md#budget-of-the-whole-path):
  the budget from a saved change to the redrawn screen, across the repositories
- [Kernel performance](https://github.com/TALXIS/metadata/blob/master/docs/design/structure/performance.md): the
  kernel's budgets for a workspace
