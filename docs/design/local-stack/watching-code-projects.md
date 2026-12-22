# Watching code projects

A [code project](https://github.com/TALXIS/metadata/blob/master/docs/design/versions/compiled-content.md#build-output)
compiles content that a solution declares, such as a script library, a plug-in or a code component. This page says how
the local process keeps the output of each code project current while the local stack runs.

## How it works

The local process runs a watcher for each code project in use. The build SDK names each code project's watch or build
command and its output folder
([BCP-1](https://github.com/TALXIS/metadata/blob/master/docs/platform/local-development/building-code-projects.md#bcp-1)).

## Rules

- <a id="wcp-1"></a>WCP-1 DO let the local process run each code project's watch or build command, as the build SDK
  names it, and follow its output folder
- <a id="wcp-2"></a>WCP-2 DO start a code project's watcher only when its sources change or its output is first needed,
  and stop it when idle. One watcher can hold hundreds of MB

## Related

- [Building code projects](https://github.com/TALXIS/metadata/blob/master/docs/platform/local-development/building-code-projects.md):
  the commands and the outputs of a code project
- [Build output](https://github.com/TALXIS/metadata/blob/master/docs/design/versions/compiled-content.md#build-output):
  the output folder as a metadata source, and compiled content in a metadata version
- [Running the local stack](running-the-local-stack.md#the-development-loop): what starts the watchers
- [From an edit to the screen](https://github.com/TALXIS/metadata/blob/master/docs/platform/local-development/from-edit-to-screen.md):
  how a new output reaches an open screen
- [Debugging and tracing](debugging-and-tracing.md): the source maps of an output, served to a debugger
