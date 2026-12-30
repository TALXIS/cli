# Language server process

The command line runs the kernel's
[language features](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/language-server.md) as a
language server process, within the budget of
[performance](https://github.com/TALXIS/metadata/blob/master/docs/design/structure/performance.md). An editor such as VS
Code connects to that process. The command line, not the editor, is the entry point
([RUN-1](local-stack/running-the-local-stack.md#run-1)). Open: whether it runs inside the local process of the workspace
folder or as a process of its own.

## Rules

- <a id="lsr-1"></a>LSR-1 DO send a
  [workspace edit](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#workspace-edit) that an
  editor asked for to that editor as text edits it applies, never to disk
  ([LS-3](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/language-server.md#ls-3))
- <a id="lsr-2"></a>LSR-2 DO give a coding agent the same diagnostics and workspace edits after each edit as an editor
  gets
  ([CL-1](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/command-line-and-build.md#cl-1))
- <a id="lsr-3"></a>LSR-3 DO keep the `version` that LSP requires for each open document. A workspace edit is checked by
  content hashes all the same
  ([WE-8](https://github.com/TALXIS/metadata/blob/master/docs/design/changing/workspace-edits.md#we-8))
- <a id="lsr-4"></a>LSR-4 DO write a workspace edit from another client, such as `txc`, to disk, and merge it into an
  editor's unsaved buffer through LSP `workspace/applyEdit`. Where both touch the same lines, write to disk only and
  tell the user

## Related

- [Language server](https://github.com/TALXIS/metadata/blob/master/docs/design/apis-and-tools/language-server.md): the
  features, which the kernel supplies as an API package
- [Workspace edits](https://github.com/TALXIS/metadata/blob/master/docs/design/changing/workspace-edits.md): how an edit
  is applied and checked in memory
  ([WB-2](https://github.com/TALXIS/metadata/blob/master/docs/design/formats/writing-back.md#wb-2) and
  [WB-3](https://github.com/TALXIS/metadata/blob/master/docs/design/formats/writing-back.md#wb-3) say how it is written)
- [Running the local stack](local-stack/running-the-local-stack.md): the entry point, which runs the language server
- [TALXIS repositories](https://github.com/TALXIS/metadata/blob/master/docs/platform/repositories.md#repositories): the
  repositories of the command line and the editor extension
