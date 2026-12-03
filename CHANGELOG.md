# Changelog

One entry per user-facing change, newest first, under `## Unreleased`. The rules
are in `AGENTS.md` under **Versions and changelog**.

## Unreleased

Nothing yet.

## aimock-v0.2.0

- aimock answers at the path the client builds. Chat completions are served at
  any path ending in `chat/completions` and responses at any path ending in
  `responses`, so a client pointed at Azure OpenAI's
  `/openai/v1/...`, `/openai/deployments/{deployment}/...`, or a gateway's
  staged prefix needs no path mapping. `Aimock:AcceptAnyBasePath` set to
  `false` keeps aimock on `/v1/` only.

## aimock-v0.1.0

- aimock is published to nuget.org as `Aimock`. A release is a tag
  (`aimock-v<semver>`); the publish workflow verifies, packs at the tag's
  version, and pushes using trusted publishing, so no feed credential is
  stored. The package carries the MIT license and this README, and
  `scripts/smoke.sh` proves a published version installs and serves.
- aimock embeds in a host app. `src/Aimock` is now the `Aimock` NuGet
  library: `AddAimock` registers the services and `MapAimock` mounts
  chat-completions, responses, models, and healthz inside any ASP.NET Core
  host, so a test project serves the mock in-process with no second process
  and no port. `src/Aimock.Host` is the thin executable that keeps the
  standalone service unchanged; the local run command moved to
  `dotnet run --project src/Aimock.Host`. CI packs the library and attaches
  the package as an artifact on every run; publishing to a feed is not part
  of this change.
- The Responses API endpoint answers in all three modes. `POST
  /v1/responses` returns a completed Responses-shaped answer in fake mode
  (output text echoes the last user input; `text.format` `json_schema` gets
  a schema-conforming JSON instance and `json_object` gets a JSON object),
  records upstream exchanges keyed by the request hash in record mode, and
  replays them verbatim in replay mode. Streaming requests are rejected
  with a clear 400.
- Fake mode answers tool requests with a tool call. A request that declares
  `tools` gets one tool call for the first declared tool, with arguments that
  conform to the tool's parameters schema and a deterministic call id; the
  turn after a tool result gets a plain answer, so agent loops run and
  terminate against fake mode. Streaming carries the tool call in one event.
- Fake mode injects faults on demand. Two new settings: `Aimock:FaultRate`
  (fraction of requests that fault, 0 disables) and `Aimock:FaultKind`
  (`429`, `500`, `malformed`, or `cycle`). A tripping request gets a 429 with
  `Retry-After`, a 500, or a 200 with a non-JSON body, chosen
  deterministically from the request hash. Retry and backoff paths of OpenAI
  clients are now testable without network.
- Fake mode streams. A `stream: true` chat-completions request now gets
  OpenAI chunk events (role, one event per word of the same content a
  non-streaming request would get, finish, `[DONE]`), and
  `stream_options.include_usage` adds the usage event. The streaming and
  non-streaming forms of one conversation share the same response id, which
  is now derived from the request without its transport flags. Record proxies
  streams like any other request and replay returns them verbatim; the old
  400 for streaming is gone.
- Fake mode answers structured output requests. A `response_format` with
  `type: "json_schema"` now gets back assistant content that parses as JSON
  and conforms to the request's schema: every required property present with
  a fixed value of the declared type, nested objects filled, one item per
  array, enum properties carrying a declared value. `type: "json_object"`
  gets a JSON object. Strict structured-output clients work in fake mode
  without a recorded fixture.
- aimock stands up: one .NET 10 minimal-API service mimicking OpenAI's
  `/v1/chat/completions` and `/v1/models`, with three modes — `fake`
  (deterministic in-memory answers), `record` (proxy a real upstream and save
  each exchange to `recordings/`), and `replay` (answer from recordings, no
  network, loud 404 on a miss). Streaming requests are rejected with a clear
  error. 8 tests cover the surface.
