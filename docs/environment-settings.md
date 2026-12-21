# Environment settings

`txc env setting` provides a single interface for reading and updating environment-level settings across Power Platform. Under the hood, settings are stored in several different places — the CLI abstracts that away so you don't have to know which API backs each setting.

```sh
txc env setting list [--filter <substring>] [--format json|text]
txc env setting set <setting> <value> [--app <app unique name>] [--solution <solution unique name>]
txc env theme get | set | reset
```

All commands respect `--profile` for targeting a specific environment. See [profiles-and-authentication.md](profiles-and-authentication.md).

## Common recipes

### Disable AI and Copilot features

Copilot and AI features are enabled by default in new environments. You can turn them off individually or in bulk. This is common for production environments where you want to reduce noise and unexpected AI-generated content.

**Disable Copilot control in model-driven apps:**
```sh
txc env setting set appcopilotenabled 0
```

**Disable AI form fill assistance (automatic predictions on edit forms):**
```sh
txc env setting set FormPredictEnabled 0
```

**Disable AI form insights:**
```sh
txc env setting set EnableFormInsights false
```

**Disable AI Builder preview scenarios:**
```sh
txc env setting set paipreviewscenarioenabled false
```

**Disable AI Prompts:**
```sh
txc env setting set aipromptsenabled false
```

**Disable the maker Copilot bot:**
```sh
txc env setting set powerappsmakerbotenabled false
```

You can verify the changes by listing the relevant settings:
```sh
txc env setting list --filter copilot
txc env setting list --filter ai
```

### Enable code-first apps

Power Apps code-first (custom pages, code components beyond PCF) requires an explicit opt-in at the environment level via the control plane:

```sh
txc env setting set PowerApps_AllowCodeApps true
```

Verify:
```sh
txc env setting list --filter AllowCodeApps
```

### Auditing

Enable or disable Dataverse auditing:

```sh
txc env setting set isauditenabled true
```

### File upload limits

Increase the maximum file upload size (in KB):

```sh
txc env setting set maxuploadfilesize 131072
```

### Blocked file extensions

Update the list of blocked attachment file extensions:

```sh
txc env setting set blockedattachments "exe;bat;com;cmd"
```

### Setting definitions: app-level values and solutions

Settings that come from Dataverse setting definitions (the "Solution settings" source below) are written through the `SaveSettingValue` action, which creates or updates the `organizationsetting` row. Values are checked against the definition's type, so `true`/`false`, `1`/`0` and `yes`/`no` all work for Boolean settings.

```sh
# app-level value instead of the environment-level one (the app is published afterwards)
txc env setting set EnableFormInsights false --app contoso_sales

# add the value to an unmanaged solution so it ships with it
txc env setting set EnableFormInsights false --solution ContosoCore
```

Some definitions can only be set per app (use `--app`) or only for the whole environment (drop `--app`); the CLI tells you which.

### Modern app theme

`txc env theme` sets the [modern theme](https://learn.microsoft.com/power-apps/maker/model-driven-apps/modern-theme-overrides) of model-driven apps. It generates the `CustomTheme` XML, creates or updates the theme and logo web resources, publishes them and points the `CustomThemeDefinition` setting at the theme:

```sh
txc env theme set --base-color "#212121" --header-background "#212121" --header-foreground "#FFFFFF" \
    --logo ./logo.svg --logo-tooltip "Contoso" --solution ContosoCore

txc env theme get
txc env theme reset
```

- `--name` sets the theme web resource name (with publisher prefix). Without it, `--solution` is required and the theme is named `<publisher prefix>_customtheme`.
- The logo is uploaded as `<name>_logo.<ext>` (.svg, .png, .jpg, .gif, .ico; 156x48 px is the recommended size).
- Header hover, pressed and selected colours are derived from `--header-background` unless given with `--header-background-hover`, `--header-background-pressed` and `--header-background-selected`. Without any `--header-*` option no `AppHeaderColors` element is written.
- `reset` removes the environment-level value; the web resources are kept.
- Apps only show the theme when they use the new look.

## Discovering settings

List all settings and filter by keyword:

```sh
# Show everything related to email
txc env setting list --filter email

# Show everything related to auditing
txc env setting list --filter audit

# Show all Power Pages settings
txc env setting list --filter powerPages

# Export all settings as JSON for comparison or backup
txc env setting list --format json > settings-backup.json
```

The `--filter` option does a case-insensitive substring match on the setting name.

## How it works

Power Platform stores environment settings across multiple APIs due to historical reasons. `txc` queries all of them in parallel and merges the results:

| Source | Examples |
|--------|----------|
| Control plane (`api.powerplatform.com`) | `PowerApps_AllowCodeApps`, `copilotStudio_ConnectedAgents`, SAS IP restrictions |
| Organization table (Dataverse) | `isauditenabled`, `maxuploadfilesize`, `blockedattachments`, `aipromptsenabled` |
| Solution settings (Dataverse setting definitions) | `EnableFormInsights`, `FormPredictEnabled`, `CustomThemeDefinition` |
| Copilot governance | `PowerPlatform_Anthropic` and other AI model access toggles |

When updating, the CLI automatically routes to the correct backend based on the setting name. You don't need to know where a setting is stored. `--app` and `--solution` only apply to setting definitions.
