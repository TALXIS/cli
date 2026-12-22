# Following workspace files

A process host that keeps a workspace loaded also follows its files, so that its metadata describes what is on disk.
This page says how it notices a change, and when it may answer a request.

## How it works

People and other tools change files in the workspace folder while a process host keeps the workspace loaded. One such
process host is the local process of a
[local environment](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#local-environment).
Watching the files is the process host's job ([FOL-1](#fol-1)). It hands each changed file to the core as contribution
changes ([MV-15](https://github.com/TALXIS/metadata/blob/master/docs/design/versions/metadata-versions.md#mv-15)). A Git
branch switch or a generator writing many files is one burst ([FOL-6](#fol-6)). What the kernel does with a half-written
file is in [MV-5](https://github.com/TALXIS/metadata/blob/master/docs/design/versions/metadata-versions.md#mv-5).

## Rules

- <a id="fol-1"></a>FOL-1 DO follow, in a process host that keeps a workspace loaded, the files that people and other
  tools change in the workspace folder. Its metadata would otherwise describe files that are no longer on disk
- <a id="fol-2"></a>FOL-2 DO confirm each file that a watcher reports by its content hash. An equal file, the echo of
  the process host's own write included, then changes nothing
  ([MV-6](https://github.com/TALXIS/metadata/blob/master/docs/design/versions/metadata-versions.md#mv-6))
- <a id="fol-3"></a>FOL-3 DO rescan the folder by size and modified time where events may be lost, and read only the
  files that differ. A watcher loses events when it overflows, and on network shares and container mounts
- <a id="fol-4"></a>FOL-4 DO answer a request only on current metadata, with every file change made before the request
  in its metadata version. An agent that writes a file and runs a command at once would otherwise get answers about the
  old content
- <a id="fol-5"></a>FOL-5 DO watch only the files of the solutions being built. The solutions they depend on come from
  nupkgs, which never change, or from captures that the process host fills in itself
- <a id="fol-6"></a>FOL-6 DO hand the files of one burst, such as a Git branch switch or a generator's output, to the
  kernel together. They then make one metadata version
  ([MV-3](https://github.com/TALXIS/metadata/blob/master/docs/design/versions/metadata-versions.md#mv-3))

## Acceptance

- After a Git branch switch, the next request is answered on the files of the new branch, from one metadata version

## Related

- [Metadata versions](https://github.com/TALXIS/metadata/blob/master/docs/design/versions/metadata-versions.md): how a
  change becomes the next metadata version
- [Metadata sources](https://github.com/TALXIS/metadata/blob/master/docs/design/workspace/metadata-sources.md): where
  the metadata of a workspace comes from
- [Running the local stack](running-the-local-stack.md#the-entry-point): the local process that keeps a workspace loaded
- [From an edit to the screen](https://github.com/TALXIS/metadata/blob/master/docs/platform/local-development/from-edit-to-screen.md):
  what happens after the file was read
