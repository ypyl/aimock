# aimock

A small ASP.NET Core service that mimics OpenAI's chat-completions API for
tests. Point any OpenAI-compatible client at it and get answers without a live
model, or capture real traffic once and replay it forever.

This repo follows the AI-first process: `AGENTS.md` is the operating contract,
`adr/` holds decisions, `openspec/specs/` holds behavior. This file is the tour.

## Modes

One setting picks the behavior (`Aimock:Mode` in `appsettings.json`, or
`Aimock__Mode` as an environment variable).

| Mode | What a POST to `/v1/chat/completions` does |
|------|---------------------------------------------|
| `fake` | Builds a deterministic OpenAI-shaped response in memory. The assistant repeats the last user message; the response id is derived from the request, so tests can assert on it. A `response_format` request gets JSON instead: `json_schema` produces an instance that conforms to the request's schema (required properties filled with fixed values of the declared types), `json_object` produces `{}`. A `stream: true` request gets OpenAI chunk events, one per word, ending in `[DONE]`; `stream_options.include_usage` adds the usage event. No timing simulation: events arrive as fast as the server writes them. A request with `tools` gets one tool call for the first declared tool, with arguments that conform to its parameters schema; the turn after a tool result gets a plain answer, so agent loops terminate. |
| `record` | Forwards the raw request body to a real upstream (`Aimock:UpstreamBaseUrl`), returns the real response, and saves request + response as one JSON file under `Aimock:RecordingsPath`, keyed by the request hash. |
| `replay` | Looks the request hash up in the recordings and returns the stored response verbatim, with the recorded status and content type. No network. A miss is a loud 404 (`aimock_replay_miss`) naming the hash. |

Replay matches the exact request bytes. Change one byte and it misses — that is
the point: tests pin their conversations.

## Endpoints

The path a client builds is not aimock's business. Chat completions answer at
**any** path whose last two segments are `chat/completions`, and responses at
**any** path whose last segment is `responses`, so `/openai/v1/...`,
`/openai/development/v1/...`, and
`/openai/deployments/my-deployment/...?api-version=...` all reach the same
handler with the same answer. A path that ends in neither is a 404 naming the
two tails aimock serves. Set `Aimock:AcceptAnyBasePath` to `false` to serve
`/v1/chat/completions` and `/v1/responses` and nothing else.

- `POST …/chat/completions` — the main event. Streaming and
  non-streaming both work in fake mode; record proxies a stream like any
  other request (the body is saved raw, without pacing) and replay returns
  a recorded stream verbatim.
- `POST …/responses` — the Responses API surface, in all three modes.
  Fake mode returns a completed response whose output text echoes the last
  user input; a `text.format` of `json_schema` makes that text a
  schema-conforming JSON instance and `json_object` makes it a JSON object.
  Record and replay work exactly like chat, keyed by the request hash.
  `stream: true` is rejected with a clear 400 until a change needs it.
- `GET /v1/models` — lists the fake model (`Aimock:FakeModel`).
- `GET /healthz` — reports the running mode.

## Embedding

The same endpoints ship as the `Aimock` NuGet library, so an ASP.NET Core
test host can serve them in-process: no second process, no port. The public
surface is two extension methods and the options.

```csharp
using Aimock;

builder.Services.AddAimock();          // binds the "Aimock" config section
// ... build the app ...
app.MapAimock();                       // …/chat/completions, …/responses,
                                      // /v1/models, /healthz
```

`AddAimock` takes an optional delegate that runs after configuration
binding, for tests that configure in code:

```csharp
builder.Services.AddAimock(o => o.Mode = "fake");
```

The package is published to nuget.org as `Aimock`:

```bash
dotnet add package Aimock
```

Versions are released from tags (`aimock-v0.1.0`), never from a file.
Publishing runs in `.github/workflows/publish.yml` with trusted publishing:
GitHub Actions mints an OIDC token, nuget.org exchanges it for a one-hour
key, and no feed credential is stored anywhere. A published version cannot be
deleted, so the release procedure in `AGENTS.md` cuts the tag only from a
green trunk tip; see `adr/0003-publish-to-nuget.md`.

Every CI run also attaches the package as an artifact, so an unreleased build
can be inspected without publishing. Cutting a release, proving it, and what
to do when it goes wrong are in [`docs/release.md`](docs/release.md).

## Configuration

`appsettings.json`, environment variables (`Aimock__...`), or command line
(`--Aimock:...`). Keys with dashes (like `x-opencode-session`) only work via
the latter two.

```json
{
  "Aimock": {
    "Mode": "fake",
    "RecordingsPath": "recordings",
    "UpstreamBaseUrl": "https://api.openai.com/v1",
    "UpstreamApiKey": "",
    "UpstreamHeaders": { "x-opencode-session": "my-tests" },
    "FakeModel": "aimock-fake",
    "AcceptAnyBasePath": true,
    "FaultRate": 0,
    "FaultKind": "cycle"
  }
}
```

`UpstreamApiKey` is sent as the Bearer token in record mode; when empty, the
caller's own Authorization header is forwarded. `UpstreamHeaders` carries any
headers a gateway requires (OpenCode Go, for instance, rejects requests without
`x-opencode-session`). `AcceptAnyBasePath` is the path match described under
**Endpoints**: `true` accepts the client's base path, `false` accepts only
`/v1/...`.

Fault injection, fake mode only: `FaultRate` is the fraction of requests that
get a fault instead of an answer (0 disables it), and `FaultKind` picks which:
`429` (with `Retry-After: 1` and an OpenAI-shaped rate-limit body), `500`
(server-error body), `malformed` (200 with a body that is not JSON), or
`cycle` to rotate through all three. The decision comes from the request hash,
so the same request always gets the same fault and tests stay deterministic.

## Usage

Fake, for a test run:

```bash
dotnet run --project src/Aimock.Host -- --urls http://localhost:5099
curl http://localhost:5099/v1/chat/completions \
  -H "Content-Type: application/json" \
  -d '{"model":"gpt-4o-mini","messages":[{"role":"user","content":"hi"}]}'
```

Record once against a real provider (OpenCode Go example), then replay:

```bash
Aimock__Mode=record \
Aimock__UpstreamBaseUrl=https://opencode.ai/zen/go/v1 \
Aimock__UpstreamApiKey=oc_sk_... \
dotnet run --project src/Aimock.Host -- --urls http://localhost:5099 \
  --Aimock:UpstreamHeaders:x-opencode-session=aimock-tests
# ...exercise the client, then stop the tool...

Aimock__Mode=replay dotnet run --project src/Aimock.Host -- --urls http://localhost:5099
# same requests, same responses, zero network
```

Recorded conversations are inspectable JSON in `recordings/`. The directory is
gitignored by default: commit a fixture copy deliberately, since recorded
traffic can hold private content.

## Development

```bash
dotnet test     # 31 tests: fake determinism, streaming, structured output,
                # tool calls, fault injection, responses API, embedding,
                # replay miss, record/replay roundtrip, auth and header
                # forwarding, models list
dotnet pack src/Aimock -c Release -p:Version=<semver>   # the Aimock package
bash scripts/smoke.sh <semver>                          # install it and serve
```

Layout: `src/Aimock` (the library that packs as `Aimock`),
`src/Aimock.Host` (the thin executable), `tests/Aimock.Tests` (xUnit over
`WebApplicationFactory` and an embedded host), `adr/` (decisions),
`openspec/` (behavior specs).
