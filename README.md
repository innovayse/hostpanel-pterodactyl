# Hostpanel Pterodactyl plugin

A Hostpanel provisioning plugin for the [Pterodactyl](https://pterodactyl.io) game server panel. It creates a game server
for a client from an egg with the limits of the product package, and the client's panel user when there is none; it
suspends, unsuspends and deletes the server, changes its build limits when the package changes, and tests the connection
with the saved server.

The plugin is built on the public `Hostpanel.Sdk` package, ships as a signed plugin package from this repository, and is
not part of the host. Operators install the signed zip on the Plugins page.

## Panel versions

| Panel | Status |
|---|---|
| 1.x (Application API, `1.0-develop`, latest release 1.15.3) | Written against the panel's source and API documentation. **Not yet run against a live panel**: fill this row with the exact versions after the sandbox check below. |
| 2.0 (beta) | Not supported. The 2.0 documentation says the nest endpoints are removed, and the plugin reads eggs through `/nests/{nest}/eggs/{egg}`. |

## What it does

| Operation | Application API calls | Answer |
|---|---|---|
| Create | `GET /servers/external/{id}`; `GET /nests/{nest}/eggs/{egg}?include=variables`; `GET /users/external/{id}`, `GET /users?filter[email]=…&per_page=100&page=N` (every page), `POST /users` when needed; `POST /servers` with `deploy.locations` | `Pending` while the panel installs, `Succeeded` when it is installed at once, `AlreadyApplied` on a repeat after the install |
| Suspend / unsuspend | `GET /servers/{id}`, then `POST /servers/{id}/suspend` or `/unsuspend` only when the state differs | `Succeeded`, then `AlreadyApplied` |
| Terminate | `GET /servers/{id}`, then `DELETE /servers/{id}` (not forced) | `Succeeded`, then `AlreadyApplied` |
| Change package | `GET /servers/{id}`, then `PATCH /servers/{id}/build` with the primary allocation, `limits` and `feature_limits` | `Succeeded`; a repeat sets the same values |
| Test connection | `GET /servers?per_page=1` | `Connected` with the server count; no version (the API reports none) |
| Change password, single sign on, usage, account listing | none | `NotSupported` (see below) |

### Idempotency and failing safely

- Every server the plugin creates carries the external id `hostpanel-service-{serviceId}`. The panel keeps external ids
  unique (`unique:servers`) and can look a server up by it, so a create looks first and never makes a second server. If
  the answer of a create is lost (a timeout), the retry finds the server. If two attempts race, the panel refuses the
  second external id and the plugin answers with the first server.
- The provisioning reference is the panel's internal server id. Every operation reads the server first and acts only
  when it carries the service's external id; otherwise it answers `Refused(AccessDenied)` and changes nothing.
- The panel installs a new server in the background (`status: "installing"`). Until a repeat finds it installed, the
  create answers `Pending`, so a service is never reported active early. An installation that failed is refused.
- A panel that cannot be reached, times out, answers a server error, answers HTTP 401 or 403, or answers something that
  is not its JSON makes the operation throw, so the host retries and the service stays pending.
- Terminate is not forced: a forced delete would remove the panel's record while the daemon (Wings) still holds the
  container and files. When Wings is down the panel refuses the delete and the host retries.

### The panel user

The user is found by the external id `hostpanel-client-{clientReference}`, then by the client's e-mail address (the panel
keeps both unique), and created only when neither finds one, with the user name and password from the host. A user found
by e-mail address is reused. A root administrator is never made the owner of a client's server (`Refused(AccessDenied)`).
Terminate keeps the user: it may own other servers.

## Credentials

Create an **Application API key** in the panel under Admin, Application API, with read and write access to Servers, Users,
Nests and Eggs, Locations and Nodes, owned by a root administrator. Save it as the server's **API token** in Hostpanel,
with the panel's host name and **HTTPS on**. Leave the port empty for 443.

- The key must start with `ptla_`. A Client API key (`ptlc_`) is refused.
- The key is sent only as `Authorization: Bearer …` and only over HTTPS; a server saved without HTTPS is not called.
- Certificates are validated by the host's transport. Accepting a self signed certificate is the operator's per server
  setting in the host, never the plugin's.
- The host stores the key encrypted (it is a `[SecretMember]` of `PanelServerConnection`). The plugin never writes it, the
  client's password or e-mail address, or a panel answer, to a log line, an error message or a result. Tests assert this.

## Settings

Egg, nest and location ids differ from one panel to another, so the package plans are saved on each server.

| Where | Key | Type | What |
|---|---|---|---|
| Server (`serverSettings`) | `package_plans` | text area | A JSON object mapping each product package name (exact, case sensitive) to its plan on that server's panel. Used for a product whose options carry no plan. |
| Plugin (`settings`) | `package_plans` | text area | **Deprecated.** The same JSON object for every server. Read only for a server that has no `package_plans` of its own, so existing installs keep working; move it to each server. |

The plan of a product is taken from the first of these that is set, and that source is the whole answer: product options,
then the server's `package_plans`, then the global `package_plans`. A package missing from the source in use, or a source
that is not a JSON object, is refused as `PackageUnknown`; plans are never mixed between sources.

A product can instead carry its plan in its panel options, one `key=value` each, with the members below as keys
(`nest=1`, `egg=3`, `location=1`, `memory=2048`, `disk=10240`, `cpu=100`, `dockerImage=…`) and each egg variable as
`env.NAME` (`env.SERVER_JARFILE=server.jar`). Options that name any plan member are the product's whole plan: a broken
one is refused, never mixed with a `package_plans` setting.

```json
{
  "minecraft-2g": {
    "nest": 1, "egg": 3, "location": 1,
    "memory": 2048, "swap": 0, "disk": 10240, "io": 500, "cpu": 100,
    "databases": 1, "backups": 2, "allocations": 1,
    "dockerImage": null, "startup": null,
    "environment": { "SERVER_JARFILE": "server.jar" }
  }
}
```

- `nest`, `egg`, `location`, `memory` (MiB), `disk` (MiB) and `cpu` (percent of one core) are required.
- `swap` (MiB, -1 unlimited) and `databases`, `backups`, `allocations` default to 0; `io` (10 to 1000) to 500.
- `dockerImage` and `startup` default to the egg's own. `environment` overrides the egg variable defaults.
- A plan with an unknown member, a value outside the panel's own validation range, or a broken variable is left out, so
  its package is refused as `PackageUnknown` instead of being built wrong. A package with no plan is refused the same way.

## What the panel's API cannot do (vendor limits)

- **No node on its own.** The Application API either takes a free allocation id (`allocation.default`) or deploys to a list
  of locations (`deploy.locations`), where the panel picks a node with room and a free port. A plan names a location; to
  pin a node, use a location that holds only that node.
- **No egg change on a package change.** `PATCH /servers/{id}/build` changes limits only. A plan on another egg is refused;
  moving a server to another egg is an operator action.
- **No version.** No Application API route reports the panel version, so the connection test gives none.
- **No usage figures and no sign in link.** Usage is only on the Client API, which needs the owner's key.
- **Password change** is not offered: the panel user is shared by all of the client's servers.

## Assumptions to verify in the sandbox

Verified from the panel source (`routes/api-application.php`, `StoreServerRequest`, `UpdateServerBuildConfigurationRequest`,
`StoreUserRequest`, the transformers and `Handler`), not yet against a running panel:

1. `GET /users?filter[email]=…` is a partial match (Spatie QueryBuilder) and paginated; the plugin reads every page
   (100 users each, at most 50 pages, else the create fails and is retried) and keeps only an exact match, ignoring case.
   Several users with exactly that address are ambiguous: the create is refused (`Other`) and no user is picked or made.
2. A missing record answers HTTP 404 (Laravel turns `ModelNotFoundException` into it before the panel's handler).
3. `include=variables` on an egg nests the variables under `attributes.relationships.variables.data[].attributes` with
   `env_variable` and `default_value`.
4. `POST /servers` answers HTTP 201 with the server resource, and `status` is `installing` until Wings reports the install.
5. When no node in the location has room, the panel answers an error that is not HTTP 422; the plugin then throws and the
   host retries.

## Gaps in the host and the SDK

- A host older than the one that ships SDK 3.19.0 passes no server settings (`PanelServerConnection.Settings` is empty)
  and no product options, so on such a host only the deprecated global `package_plans` is read.

## Development

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```

Build and test in the dev containers. The tests never touch the network: `Support/FakePterodactyl` is an in memory
Application API with the panel's documented answer shapes. See [rules/](rules/README.md) before changing code.
