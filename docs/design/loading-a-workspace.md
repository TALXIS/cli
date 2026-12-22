# Loading a workspace

A command that works on source files, the local process and the language server each load a
[workspace](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#workspace) through the kernel. This
page says what the command line resolves before a load, and which build steps it runs on what was loaded.

## How it works

The command line restores nupkgs, signs in and chooses the environment before a load. A command that works only against
an environment signs in and loads no workspace. The kernel itself calls no NuGet feed and no environment during one
([SRC-4](https://github.com/TALXIS/metadata/blob/master/docs/design/workspace/metadata-sources.md#src-4)).

| Input | Resolved by |
|---|---|
| Nupkgs | A NuGet restore, as in a build ([workspace dependencies](https://github.com/TALXIS/metadata/blob/master/docs/design/workspace/workspace-dependencies.md)) |
| Sign-in | The kernel's Dataverse access library, which every process host shares ([DVA-1](https://github.com/TALXIS/metadata/blob/master/docs/design/libraries/dataverse-access-library.md#dva-1)) |
| Environment | The profile of the command ([profiles and authentication](../profiles-and-authentication.md)) |

The local process lives longer than a build process that is reused. An extension of the kernel whose assembly it locks
can't be rebuilt until it ends
([EX-6](https://github.com/TALXIS/metadata/blob/master/docs/design/structure/extensions.md#ex-6)).

## Rules

- <a id="ldw-1"></a>LDW-1 DO run the build's kernel steps, with the build's parameters, on every workspace that a
  command, the local process or the language server loads. They would otherwise see other metadata than the build packs
  ([BST-1](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/build-steps.md#bst-1)). A folder
  without a project, such as an unpacked solution zip, has no build and loads as it is

## Related

- [Build steps](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/build-steps.md): what a build
  changes in metadata, each change a step of the kernel
- [Command line and build](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/command-line-and-build.md):
  the one entry point of the kernel for both
- [Following workspace files](local-stack/following-workspace-files.md): how a loaded workspace stays current
- [Where local state lives](local-stack/where-local-state-lives.md): where fetched metadata is kept
