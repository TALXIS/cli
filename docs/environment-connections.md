# Connectors, connections and connection references

`txc env connector`, `txc env connection` and `txc env connection-reference` manage the three things a Power Platform integration is made of. They work against the live environment of the active profile (see [profiles-and-authentication.md](profiles-and-authentication.md)) and are not related to `txc config connection`, which stores *local* environment endpoints.

A **connector** is the type of integration, a **connection** is a stored sign-in for one connector (per environment, never exported, its id differs everywhere), and a **connection reference** is a solution component with a stable logical name that points at a connection. Flows bind to connection references so a solution never carries connection ids or credentials.

## Connectors

```sh
txc env connector list [--filter <text>] [--kind built-in|custom] [--top <n>]
txc env connector get <connector> [--filter <text>]
```

Commands that act on an existing connection take its id; `--connector` is then optional and only needed when the same id exists under several connectors.

Use the **logical name** shown by `connector list` wherever a command takes `--connector`. For a custom connector it is the same in every environment, unlike its apiId, which carries an environment-specific hash. An apiId or an exact display name also works.

## Connections

```sh
txc env connection create --connector <c> --display-name <name> \
    [--auth-method <name>] [--param name=value ...] \
    [--secret-from-env name=ENV_VAR ...] [--no-consent]
txc env connection list [--connector <c>] [--filter <text>]
txc env connection get <connection-id> [--connector <c>]
txc env connection test <connection-id> [--connector <c>]
txc env connection delete <connection-id> [--connector <c>] --yes
```

`create` is idempotent by connector and display name and works without a browser:

```sh
# A custom connector that needs no authentication
txc env connection create --connector almlab_connectorsopenfoodfacts --display-name "Food Facts"

# A user-delegated OAuth connector, signed in silently with a user credential
txc env connection create --connector shared_office365users --display-name "Mail"

# A service principal; the secret is read from the environment, never from the command line
txc env connection create --connector shared_commondataserviceforapps --display-name "Dataverse (deploy)" \
    --auth-method ServicePrincipalOauth \
    --param token:clientId=<app id> --param token:TenantId=<tenant id> \
    --secret-from-env token:clientSecret=DEPLOY_SECRET
```

Connectors that need a person to sign in (no on-behalf-of support) return `status: consent-required` and a `consentLink`, and exit 1. A service-principal profile cannot complete user consent. `connection list` shows the connections you own or can use; one created by another identity appears once it is shared with you.

The `status` of `create` is `created`, `updated`, `unchanged`, `consent-required` or `failed`; `connectionStatus` is the platform's own state.

## Sharing a connection

```sh
txc env connection permission list <connection-id> [--connector <c>]
txc env connection permission add <connection-id> [--connector <c>] \
    (--user <upn|id> | --service-principal <client id|object id> | --group <id>) [--role can-view|can-view-with-share|can-edit]
txc env connection permission remove <connection-id> [--connector <c>] (same principal options) --yes
```

Binding a connection reference, or turning on a flow, is checked as the acting identity: it must own the connection or have it shared (`ConnectionAuthorizationFailed` otherwise). A pipeline that runs as a service principal therefore needs the connection shared with it. `can-view` ("can use") is enough. The owner cannot be removed.

An application identity usually cannot list environments, so for a service principal profile `txc` reads the environment id from Dataverse. If that fails, run `txc config profile validate <profile> --refresh-env-type` once with a user credential to store it.

## Connection references

```sh
txc env connection-reference list [--solution <name>] [--connector <c>] [--connection-id <id>] [--unbound] [--filter <text>]
txc env connection-reference get <logical-name>
txc env connection-reference create <logical-name> --connector <c> --display-name <name> [--solution <name>] [--connection-id <id>]
txc env connection-reference update <logical-name> [--connection-id <id>] [--display-name <name>]
txc env connection-reference delete <logical-name> --yes
```

`bindingStatus` is `bound`, `unbound`, `broken` (the connection exists but is not connected) or `unknown` (deleted, or not visible to you). A binding cannot be cleared; delete and recreate the reference.

### Deploying with references

The step-by-step recipe (connector import order, sharing with the pipeline identity, binding, verifying nothing is unbound) lives in the agent skill [`connection-management.md`](../src/TALXIS.CLI.Features.Docs/Skills/connection-management.md), which is the single authoritative copy.

### Deploying a package with settings

`txc env pkg import` can create the connections and assign them, together with environment variable values:

```sh
txc env pkg import ./MyApp.pdpkg.zip --settings-name test            # DeploymentSettings/test.json in the package's assets folder
txc env pkg import ./MyApp.pdpkg.zip --settings-file ./test.json     # a file on disk
```

One file covers every solution in the package. It has the format of `pac solution create-settings`, with an optional `Connection`:

```json
{
  "EnvironmentVariables": [
    { "SchemaName": "lab_webhookurl", "Value": "${WEBHOOK_URL}" }
  ],
  "ConnectionReferences": [
    { "LogicalName": "lab_foodfacts" },
    {
      "LogicalName": "lab_dataverse",
      "Connection": {
        "DisplayName": "Dataverse (deploy)",
        "AuthMethod": "ServicePrincipalOauth",
        "Parameters": {
          "token:clientId": "${AZURE_CLIENT_ID}",
          "token:TenantId": "${AZURE_TENANT_ID}",
          "token:clientSecret": "${DATAVERSE_CLIENT_SECRET}"
        }
      }
    }
  ]
}
```

No connection id is needed, so the same file works for every environment. For each reference, in this order:

1. With a `ConnectionId`, that connection is used. It has to exist.
2. A reference that is `bound` keeps its connection, whoever owns it. When it is the connection these settings created and all `Parameters` are available, they are written to it again, so a renewed secret takes effect.
3. Otherwise the connection with the `DisplayName` (default: the reference's logical name) is used, or created. That includes a reference bound to a connection that is not visible to you: it was deleted or belongs to someone who has not shared it.

`${NAME}` is filled in from the environment variables of the process, so keep secrets there and never in the file. An environment variable value whose `${NAME}` is not set is left as it is in the target environment; a connection that has to be created without one stops the command.

Everything is checked before the import starts. `ConnectorId` is optional and defaults to the connector in the solution. A custom connector has to be in the environment already, so import its solution first. After the import, `txc` also assigns what Package Deployer skipped, which happens when the environment already has the solution's version. Entries that match nothing in the package are warnings.

## Output and exit codes

All commands support `--format json|text`. Every mutating command reports a `status` (`created`, `updated`, `unchanged`, `assigned`, `removed`; `connection test` reports `healthy`, `unhealthy` or `untested`; the platform runs its test only for a user credential), a `statusMessage` when there is something to explain, and the same fields as the matching `get`; connection-reference `create` and `update` include the reference `id`. `connector get` lists operations under `logicalName` and `apiId`.

| Exit | Meaning |
|---|---|
| 0 | Done (including `unchanged`). |
| 1 | Consent required, failed or unhealthy; the payload is still written. |
| 2 | Invalid input or not found: unknown connector, connection or reference, ambiguous name, bad `--param`, missing environment variable. |
