# Architecture

Last verified: 2026-11-29, at commit `55ac7ef` (the `publish-to-nuget`
change). Update it in the same change that adds or removes a container, a
store, a queue, an external system, or a trust boundary.

Shape lives here, decisions live in `adr/`, behavior lives in
`openspec/specs/`. This file records none of those twice.

## Context

aimock is a mock of OpenAI's HTTP APIs for test suites: it answers instead
of a model, or captures one real conversation and replays it.

```mermaid
flowchart LR
  dev["Developer running tests"]
  consumer["Host app / test suite<br/>(ASP.NET Core)"]
  aimock["aimock<br/>[Software System]"]
  upstream["OpenAI-compatible upstream<br/>[External System]"]
  gallery["nuget.org gallery<br/>[External System]"]
  action["GitHub Actions<br/>[External System]"]

  dev -->|"runs tests against"| consumer
  consumer -->|"HTTP /v1/chat/completions, /v1/responses<br/>in-process package, or localhost port"| aimock
  dev -->|"dotnet run, or dotnet add package"| gallery
  aimock -->|"raw POST in record mode<br/>HTTPS + Bearer"| upstream
  action -->|"publishes tagged releases<br/>OIDC token exchanged for a one-hour key"| gallery
```

The boundary worth naming: **GitHub Actions to nuget.org**. The publish job
trades a short-lived OIDC token for a one-hour key, which is the only way a
package gets to the gallery. No long-lived feed credential exists
(`adr/0003-publish-to-nuget.md`).

## Containers

```mermaid
flowchart LR
  subscriber["Host app or test suite"]
  host["Aimock.Host<br/>[Container: ASP.NET Core]"]
  lib["Aimock library<br/>[Container: class library]"]
  store["Recordings<br/>[Container: JSON files on disk]"]
  upstream["OpenAI-compatible upstream<br/>[External System]"]
  gallery["nuget.org<br/>[External System]"]

  subscriber -->|"HTTP"| host
  subscriber -->|"AddAimock + MapAimock, in-process"| lib
  host -->|"same mapping"| lib
  lib -->|"read and write recordings, one file per request hash"| store
  lib -->|"record mode: raw POST upstream"| upstream
  lib -.->|"installed from"| gallery
```

| Container | Responsibility | Path | Technology |
|---|---|---|---|
| `Aimock` library | Options, fake response builders, schema walker, recordings store, mode dispatch, the four endpoints behind `AddAimock`/`MapAimock`. Packed as `Aimock`. | `src/Aimock` | .NET 10 class library, ASP.NET Core framework reference |
| `Aimock.Host` | Thin executable: `AddAimock`, `MapAimock`, run. Keeps the standalone service. | `src/Aimock.Host` | .NET 10 minimal API |
| Recordings | One JSON file per request hash: request, response, status, content type. Human-readable fixtures. | `Aimock:RecordingsPath`, default `recordings/` | Files on disk |
| CI | Verifies every push, packs the library, publishes tagged releases. | `.github/workflows` | GitHub Actions |

## Legend

| Shape | C4 element |
|---|---|
| Rounded box | Person |
| Rectangle with `[Software System]` | Software system |
| Rectangle with `[Container: ...]` | Container |
| Rectangle with `[External System]` | External system |
| Solid arrow | Synchronous call or data flow |
| Dotted arrow | Relationship outside the request path |

## Open questions

- Nothing is deployed as a service: the host runs locally, in CI, or as a
  container the consumer builds. If aimock ever ships an image, that is a
  container to add here.

## Links

- `adr/0001-single-service-hash-recordings.md`: one service, hash-keyed
  files.
- `adr/0002-embeddable-nuget-library.md`: the library and host split.
- `adr/0003-publish-to-nuget.md`: publishing and the trust boundary above.
- `openspec/specs/chat-completions/spec.md`,
  `openspec/specs/responses/spec.md`,
  `openspec/specs/embedding/spec.md`: the behavior.
