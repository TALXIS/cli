# Where local state lives

A process host keeps some state on the machine between runs, outside the repository. This page says what it keeps,
where, and what a cleaned folder costs.

## How it works

A process host keeps what it fetched from environments, and the solution state of a development environment
([LST-3](#lst-3)), in a temporary folder ([LST-1](#lst-1), [LST-2](#lst-2)). A cleaned folder costs only a rebuild:
captures are fetched again, and the next delivery sends the whole solution
([SYN-6](../environments/syncing-with-a-development-environment.md#syn-6)).

Open: where the folder of a local environment, with its database, lies for a workspace folder.

## Rules

- <a id="lst-1"></a>LST-1 DO keep a capture of an environment in a temporary folder, never in the repository, and
  rebuild it when the folder was cleaned. What a user asks a command to write, such as an export, a pull or a
  data package, goes where the user says
- <a id="lst-2"></a>LST-2 DO store everything in that folder under the user account and tenant, environment,
  [profile](../../profiles-and-authentication.md) and, where the command runs in a repository, the repository and branch
  it belongs to. Nothing then mixes between them
- <a id="lst-5"></a>LST-5 DO let only the user who runs the process host read that folder. Every user of a Linux machine
  shares one temporary folder, and entity names, attributes and forms describe a customer's business
- <a id="lst-3"></a>LST-3 DO keep the solution state of a development environment in the temporary folder of
  [LST-1](#lst-1), never in the repository
- <a id="lst-4"></a>LST-4 DO fetch from the environment the component instances that a lookup answered unknown, through
  the kernel's Dataverse access library
  ([DVA-1](https://github.com/TALXIS/metadata/blob/master/docs/design/libraries/dataverse-access-library.md#dva-1)), and
  keep them with the capture
  ([CAP-5](https://github.com/TALXIS/metadata/blob/master/docs/design/workspace/captures-of-environments.md#cap-5))

## Related

- [Live environments and captures](https://github.com/TALXIS/metadata/blob/master/docs/design/workspace/captures-of-environments.md#captures-of-environments):
  what is fetched from an environment
- [The state of an environment](https://github.com/TALXIS/metadata/blob/master/docs/design/changing/state-of-an-environment.md#the-state-of-an-environment):
  what the kernel keeps for the next solution operation
- [Writing back](https://github.com/TALXIS/metadata/blob/master/docs/design/formats/writing-back.md#wb-10): what the
  kernel never writes into the repository
- [Syncing with a development environment](../environments/syncing-with-a-development-environment.md#delta-delivery):
  the deliveries that use the solution state
- [Parallel instances and ports](parallel-instances-and-ports.md): the ports of an instance, kept in the user profile
