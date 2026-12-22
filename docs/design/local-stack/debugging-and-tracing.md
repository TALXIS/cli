# Debugging and tracing

Debugging and tracing show what a workload does while the [local stack](running-the-local-stack.md#the-development-loop)
runs. A trace viewer reads the stack's OpenTelemetry, and a debugger needs the source maps and PDBs of each build
([BCP-4](https://github.com/TALXIS/metadata/blob/master/docs/platform/local-development/building-code-projects.md#bcp-4)).

## How it works

Aspire's dashboard is one viewer of the stack's OpenTelemetry, not an orchestrator ([DBG-1](#dbg-1)).

A replay file holds an execution of a plug-in that failed in a hosted environment. The backend's nupkgs, which the local
process loads, read the file.

## Rules

- <a id="dbg-1"></a>DBG-1 DO export the local stack's OpenTelemetry from the local process only when an endpoint is set,
  and require no viewer. Any viewer then works, Aspire's dashboard included
- <a id="dbg-3"></a>DBG-3 DO replay a replay file in the local process, with a command of `txc`
- <a id="dbg-4"></a>DBG-4 DO offer a launch profile with which a debugger attaches to the local process and its plug-in
  worker in one step
- <a id="dbg-5"></a>DBG-5 DO serve the source map of each bundle and script library beside it in the local process

## Related

- [RUN-8](running-the-local-stack.md#run-8): the commands that print logs and traces without a viewer
- [Usage telemetry](../usage-telemetry.md): what `txc` reports to its maintainer, apart from the stack's OpenTelemetry
- [Building code projects](https://github.com/TALXIS/metadata/blob/master/docs/platform/local-development/building-code-projects.md#bcp-1):
  the build commands whose output a debugger reads
- [Reloading a changed control](https://github.com/TALXIS/frontend/blob/master/docs/design/hosts/reloading-a-changed-control.md):
  how the local host loads a bundle, so that the browser finds its source map
