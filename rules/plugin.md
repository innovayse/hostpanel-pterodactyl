# The plugin

> **Required:** every member documented, every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md) · [testing.md](testing.md)

This repository holds one Hostpanel provisioning plugin for the Pterodactyl game server panel, published by Innovayse. The
plugin contract is the `Hostpanel.Sdk` NuGet package, pinned to one released version in `Directory.Packages.props`. Move
the pin deliberately, with a `CHANGELOG.md` entry. The plugin ships from this repository only; it is never added to the
host.

## Layout

```
src/Innovayse.Hostpanel.Plugins.Pterodactyl/
  plugin.json                  the manifest the host reads
  Domain/                      pure rules and value types: package plans, limits, input rules, external ids, results
    Enums/                     the kinds of failure a call can end in, the server states
    Exceptions/                the one exception the application layer reacts to, carrying a failure kind
  Application/                 the entry point (PterodactylProvisioningProvider), the setting keys, the ownership guard
    Interfaces/                ports: the Application API calls the plugin makes, as IPterodactylApi
    Operations/                one class per operation: create, terminate, suspend, build change, connection test
  Infrastructure/              everything that touches the outside world; internal, the tests see it through
                               InternalsVisibleTo
    Configuration/             the panel address and key, the API routes and their names
                               PterodactylChannel sends one call; PterodactylApiClient reads what the answers mean
    Dtos/                      the panel's JSON shapes, mapped to Domain types before they leave
tests/Innovayse.Hostpanel.Plugins.Pterodactyl.Tests/   mirrors src/, plus Architecture/ and Support/
```

Dependencies point inward only: Infrastructure may use Application and Domain, Application may use Domain, Domain uses
nothing of ours. The entry point is the one Application class allowed to build the Infrastructure client, because the host
creates the plugin and the plugin has to compose itself. `Architecture/LayerDependencyTests` enforces this.

## The package

The manifest and the icon live in the project folder: `src/Innovayse.Hostpanel.Plugins.Pterodactyl/plugin.json` and
`src/Innovayse.Hostpanel.Plugins.Pterodactyl/assets/icon.svg`. `release.yml` stages the package folder from there, with
exactly these entries: the plugin assembly, `plugin.json`, `CHANGELOG.md` and `assets/icon.svg`. Never copy the whole build
output: it holds the SDK and `Microsoft.Extensions.*` assemblies the host already provides and refuses. When screenshots
are added, add them to both workflows and to the file count there.

## The manifest (`plugin.json`)

- `id` is `pterodactyl`, never changed after release.
- `author` is `Innovayse`. `type` is `Provisioning`. `capabilities` lists `provisioningPanel`, `provisioningPanelReinstall` and `provisioningPanelAccountRules`. `serverModules` lists
  `pterodactyl`.
- `entryPoint` is the full name of the provider class and must be updated if the class moves.
- `serverSettings` declares `package_plans` (per panel, since egg and location ids differ per panel) and `settings` the
  deprecated global `package_plans`, read only as the fallback for a server without its own. Texts are in en, ru and hy
  under `locales`. The keys are in `PterodactylConfigKeys`.
- `version` equals `<Version>` in the project file and the release tag, without the `v`.

## What a plugin may and may not do

- **Never carry the host's assemblies.** The SDK is referenced with `ExcludeAssets="runtime"`.
- **Reach the panel only through `IPanelTransport.CreateClient(server)`.** The plugin never creates its own `HttpClient`,
  and never turns certificate validation off; the operator's per server setting is the host's.
- **Send the key only over HTTPS.** A server saved without HTTPS is not called.
- **Never log or report a key, a password, an e-mail address or a panel response body.**
- **Refusals, missing servers and unsupported operations are outcomes**, never exceptions. Throw only when the result is
  unknown, so the host retries and the service stays pending.
- **Every operation is idempotent**, as the SDK contract states. A create finds its server by external id first.
- **No external product names other than the panel's own, no internal system names, no real server data** in code,
  comments, fixtures or documentation.

## Signing and release

An uploaded package carries a detached Ed25519 signature, `plugin.sig`, at its root, made by the release workflow in the
protected `release` environment. The private key never enters this repository.

1. Bump `<Version>` in the project file, `version` in `plugin.json`, and add a `CHANGELOG.md` section headed `## [X.Y.Z]`
   with at least 10 characters of notes.
2. Merge to `main`; `ci.yml` must be green.
3. Push the tag `vX.Y.Z`. `release.yml` verifies the versions, builds and tests, then stops at the `release` environment,
   signs the package and uploads it to the plugin marketplace.
