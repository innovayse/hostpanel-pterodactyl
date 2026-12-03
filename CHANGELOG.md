# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Reinstall (`provisioningPanelReinstall`): `POST /api/application/servers/{id}/reinstall`, which the panel answers 204 and
  runs in the background. The server is read first: one that is already installing answers `Pending` and nothing is sent,
  so a retry never wipes it twice; a suspended server is refused, and a server of another service is never touched.
- A product can carry its own plan in its product options (`PanelCreateAccountContext.ProductOptions` and
  `PanelChangePackageContext.ProductOptions`): the members of a `package_plans` entry as keys with text values
  (`egg` = `3`, `memory` = `2048`, `dockerImage`, `startup`) and each egg variable as `env.NAME`. A product whose options
  name any plan member uses that plan only, and a broken one is refused as an unknown package instead of falling back.
- Account name rules (`provisioningPanelAccountRules`): the host can check a panel user name before provisioning, with the
  same rule as the create; the panel is not contacted and every domain is accepted, since it only names the server.
- Per server package plans: `package_plans` is declared under `serverSettings` (SDK 3.19.0) and read from
  `PanelServerConnection.Settings`, because egg, nest and location ids differ per panel. When a server has it, it is the
  whole answer for that server (a missing package or a value that is not a JSON object is refused as `PackageUnknown`).
- The connection test answers `CredentialsMissing` for a server saved without an Application API key, and keeps
  `NotConfigured` for HTTPS off, an unusable address or a key that is not a `ptla_` key.

### Fixed

- The user look up by e-mail address (`GET /users?filter[email]=…`, a partial match) read only the first page, so the
  client's own user could be missed on a busy panel and a second one made. It now reads every page (`per_page=100`, at
  most 50 pages, else the outcome is unknown and the host retries), keeps only an exact match ignoring case, and refuses
  the create (`Other`) without picking or making a user when several users have exactly that address.
- The user name and egg variable name patterns end at `\z` instead of `$`, which in .NET also matches before a final
  line feed, so a name with a trailing new line is refused before any request.

### Changed

- The global `package_plans` setting is deprecated and no longer required: it is read only for a server that has no
  `package_plans` server setting, so existing installs keep working until the plans are moved to each server.
- Built on `Hostpanel.Sdk` 3.19.0. A host older than the one that sends product options and asks for a reinstall keeps
  using `package_plans` and never reinstalls; `minHostVersion` is 0.12.0, a provisional placeholder for the host release
  that ships SDK 3.19.0, to confirm when that release is cut.

## [1.0.0] - 2026-12-02

### Added

- First release: the Pterodactyl panel plugin for Hostpanel, built on `Hostpanel.Sdk` 3.11.0 and the panel's Application
  API (an Application API key, `ptla_`, sent as a Bearer token over HTTPS).
- Create: the package is mapped to a nest, an egg, a location and resource limits through the `package_plans` setting.
  The panel user is found by its external id or e-mail address, or created. The server carries the external id
  `hostpanel-service-<id>`, so a retry after a timeout finds it instead of creating a second one. A create answers
  pending while the panel installs the server.
- Suspend, unsuspend and delete a server, each safe to repeat, and only on the server whose external id belongs to the
  service.
- Change package: the build limits of the server are replaced with the limits of the new package.
- Connection test with the saved server: the key is checked against the server list, and the server count is reported.
- Single sign on, usage, password change and the account listing are answered as not supported (see the README).
