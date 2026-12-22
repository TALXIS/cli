# Usage telemetry

Usage telemetry tells the maintainer of `txc` who uses it and where the problems are. It is apart from the OpenTelemetry
of the local stack, which goes only to an endpoint that the developer sets
([DBG-1](local-stack/debugging-and-tracing.md#dbg-1)).

## How it works

Usage telemetry is on by default. What is sent, and how to opt out, is in [Telemetry](../../TELEMETRY.md).

## Rules

- <a id="tel-1"></a>TEL-1 DO send usage telemetry from every process of `txc`, the local process included, unless the
  user opted out. It shows the maintainer who uses `txc` and where it fails
- <a id="tel-2"></a>TEL-2 DO NOT let telemetry fail a command, or change its output or its exit code, where a firewall
  or a proxy blocks it. A machine with no network is a supported place to work

## Acceptance

- With no network, and with a proxy that refuses the telemetry endpoint, each command gives the same output and exit
  code as with telemetry switched off

## Related

- [What the local process holds](local-stack/what-the-local-process-holds.md#lpr-3): a local process that needs no
  network
- [Debugging and tracing](local-stack/debugging-and-tracing.md): the traces of the local stack
- [Output contract](../output-contract.md): the output and the exit codes that telemetry leaves alone
