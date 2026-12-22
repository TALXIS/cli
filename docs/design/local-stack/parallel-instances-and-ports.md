# Parallel instances and ports

Several folders of one machine can each run the local stack at the same time. This page says how the command line tells
them apart, and how each is reached.

## How it works

Several agents may work on one machine, each in a folder of its own. Each folder that runs the local stack is one
[instance](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#instance) ([INS-2](#ins-2)). Every
listener of its local process, the SDK endpoint included, takes a free port that the command line chooses for the folder
the first time it starts, and keeps it on later starts while it is free ([INS-1](#ins-1)).

Dataverse's SDK for .NET ignores the port in the address it is given ([BH01](#how-dataverse-does-it)). So each instance
gets a host name of its own. A client of the SDK reaches an instance in one of two ways:

| Client | Reaches the instance through |
|---|---|
| The command line's own calls, and every tool it starts, such as Package Deployer | A host name of the instance's own. The command line points the proxy setting of these clients at the instance's port ([INS-3](#ins-3), [BH02](#how-dataverse-does-it), [BH04](#how-dataverse-does-it)). The name is never resolved, so this needs no administrator, no certificate, no network and no port 80 |
| A tool that the command line doesn't start | A loopback address of the instance's own on port 80, where the user turns it on and the machine lets the user take that port ([INS-5](#ins-5), [INS-8](#ins-8)) |

An agent finds its instance's addresses in the JSON output of the command line's status command.

Open: how a person opens the local host when the instance runs in a container somewhere else, such as a codespace, and
the browser reaches it by a forwarded address.

## Rules

- <a id="ins-1"></a>INS-1 DO give an instance's listeners free ports at its first start, record them in the user
  profile, and keep them on later starts while free. Never let an instance listen on a fixed port, except the opt-in
  address of [INS-5](#ins-5). An address that changes on every start breaks what tools and browsers keep, and a fixed
  port collides with the next local process on the machine
- <a id="ins-2"></a>INS-2 DO run one instance for each user and workspace folder. Name it by a hash of the folder's real
  path, labeled with the folder's name or a given one, never by Git. Agents working in parallel folders then don't share
  one, and people use other source control, or lay out folders in other ways
- <a id="ins-3"></a>INS-3 DO route the command line's SDK client and every tool it starts to an instance through a proxy
  setting for the instance's host name only, and leave every other host's proxy setting as it is. Set it in code, in
  each process of `txc`, Package Deployer's included: an environment variable holds for every host. Dataverse's SDK for
  .NET ignores the port, and a proxy setting needs no administrator, certificate or network
- <a id="ins-4"></a>INS-4 DO accept, on the instance's port, requests that a client sends through the proxy setting,
  over http on loopback. The client drops any port in the address it is given ([BH01](#how-dataverse-does-it))
- <a id="ins-5"></a>INS-5 DO offer an opt-in loopback address of the local process's own on port 80, over http, for
  tools that the command line doesn't start ([BH03](#how-dataverse-does-it))
- <a id="ins-6"></a>INS-6 DO refuse a request that arrives through the proxy unless it names the local process's own
  host. The local process then never forwards a request off the machine
- <a id="ins-7"></a>INS-7 DO take the local process's certificates from a certificate authority of the local user, never
  from one shipped with `txc` or in a nupkg
- <a id="ins-8"></a>INS-8 DO go on without the loopback address on port 80, and report it, where the machine doesn't let
  the user take that port. An administrator step would block containers and locked-down machines

## How Dataverse does it

| Id | Behavior | [Evidence](https://github.com/TALXIS/metadata/blob/master/docs/contributing/recording-dataverse-behavior.md#evidence) |
|---|---|---|
| BP20 | Created with an address and a function that returns tokens, the SDK for .NET sends each token as a bearer token. It contacts no identity provider and no discovery service, and doesn't check the host name | Documentation for the function: [the constructor](https://learn.microsoft.com/dotnet/api/microsoft.powerplatform.dataverse.client.serviceclient.-ctor). Observed for the rest: [SDK for .NET source](https://github.com/microsoft/PowerPlatform-DataverseServiceClient) |
| BH01 | The SDK for .NET drops the port of the address it is given and rebuilds its addresses from the host name: 5555 became 80, and 5556 became 443. It reaches only port 443 for https and port 80 for http, and it accepts plain http. With a connection string, the first sign-in probe keeps the port; no call after a sign-in was observed | Observed: a local test, 2026-12, `ServiceClient` 1.2.10 and 1.2.27. [SDK for .NET source](https://github.com/microsoft/PowerPlatform-DataverseServiceClient), [microsoft/PowerPlatform-DataverseServiceClient#523](https://github.com/microsoft/PowerPlatform-DataverseServiceClient/issues/523) |
| BH02 | The SDK for .NET sends its organization service and Web API requests through the proxy its process sets, `HttpClient.DefaultProxy` or the `http_proxy` and `https_proxy` environment variables, unless `no_proxy` names the host. `HttpClient.DefaultProxy` applies to every `HttpClient` of the process. The SDK for .NET takes no handler or endpoint of its own. A process started from another inherits its environment variables | Observed: a local test, 2026-12, `ServiceClient` 1.2.27 |
| BH03 | The SDK for .NET reaches a backend at a loopback address other than 127.0.0.1, such as 127.0.0.2, over https on port 443 when the certificate names that address and is trusted, and over http on port 80. Two backends on 127.0.0.2:443 and 127.0.0.3:443 run side by side. A host name that resolves to such an address works the same | Observed: a local test, 2026-12, `ServiceClient` 1.2.27 |
| BH04 | Through the proxy, the SDK for .NET reaches a backend by a host name that no DNS server resolves, and resolves no name itself. Two backends, each set as the proxy of its own client, received the organization service and Web API requests with their own name as the host. Without the proxy, the client reached neither | Observed: a local test, 2026-12, `ServiceClient` 1.2.10 and 1.2.27, with backends on ports 5555 and 5556 named `dev-a.invalid` and `dev-b.invalid` |

## Acceptance

- Two agents in two folders of one machine each run an instance on free ports at the same time, and the status command
  gives each its own. The SDK for .NET reaches each, with no administrator step
- An instance that is stopped and started again has the same addresses
- Package Deployer, started by the command line, imports a PD package into an instance with no administrator step, on a
  machine with no network

## Related

- [Running the local stack](running-the-local-stack.md#the-development-loop): what an instance runs, and the launch lock
- [What the local process holds](what-the-local-process-holds.md): the sign-in, and the endpoints only the process's
  user can reach
- [Where local state lives](where-local-state-lives.md): the other state a process host keeps on the machine
- [Local environment](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#local-environment): what
  answers at an instance's addresses
