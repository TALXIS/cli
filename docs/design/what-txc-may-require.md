# What `txc` may require

`txc` serves people who have nothing but a Dataverse environment, and teams who build a
[workload](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#workload) from source files. This
page says what a command may ask of each.

## How it works

Whether someone has source files, and which
[runtime](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#runtime) a workload is deployed to,
are two separate choices.

| A command that works on | Requires |
|---|---|
| An environment or a tenant: solutions, schema, records, settings, users and roles | A sign-in to it, and `txc`. No workspace, no [local process](local-stack/what-the-local-process-holds.md), nothing else to install |
| Source files | A folder that holds them |
| The [local stack](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#local-stack) | The same folder. The local stack serves a workload that is deployed to Dataverse as well as one for the TALXIS runtime |

Most work happens in a container, often [AgentBox](https://github.com/TALXIS/agentbox), which has the tools ready.
Another container, a developer's machine or a pipeline of continuous integration does as well.

## Rules

- <a id="req-1"></a>REQ-1 DO NOT make a command against a Dataverse environment or a tenant require a workspace, a local
  process or a nupkg of TALXIS/backend or TALXIS/frontend. Many people use `txc` with Dataverse alone
- <a id="req-2"></a>REQ-2 DO offer every development tool to a workload that is deployed to Dataverse with Power Apps,
  the local stack included
- <a id="req-3"></a>REQ-3 DO NOT require AgentBox, or any other container, for a command or for the local stack

## Acceptance

- On a machine that holds nothing but `txc`, a person signs in to a Dataverse environment, queries records, adds an
  attribute and imports a solution zip
- The support desk, which is deployed to Dataverse, runs in the local stack in AgentBox, in another container and on a
  developer's machine

## Related

- [Purpose](purpose.md): who uses `txc`, and for what
- [Running the local stack](local-stack/running-the-local-stack.md): what a team tries a workload with
- [Profiles and authentication](../profiles-and-authentication.md): the sign-in to an environment
