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
| `fake` | Builds a deterministic OpenAI-shaped response in memory. The assistant repeats the last user message; the response id is derived from the request hash, so tests can assert on both. A `response_format` request gets JSON instead: `json_schema` produces an instance that conforms to the request's schema (required properties filled with fixed values of the declared types), `json_object` produces `{}`. |
| `record` | Forwards the raw request body to a real upstream (`Aimock:UpstreamBaseUrl`), returns the real response, and saves request + response as one JSON file under `Aimock:RecordingsPath`, keyed by the request hash. |
| `replay` | Looks the request hash up in the recordings and returns the stored response verbatim, with the recorded status and content type. No network. A miss is a loud 404 (`aimock_replay_miss`) naming the hash. |

Replay matches the exact request bytes. Change one byte and it misses — that is
the point: tests pin their conversations.

## Endpoints

- `POST /v1/chat/completions` — the main event, non-streaming (`stream: true`
  returns a clear 400 rather than a fake stream).
- `GET /v1/models` — lists the fake model (`Aimock:FakeModel`).
- `GET /healthz` — reports the running mode.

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
    "FakeModel": "aimock-fake"
  }
}
```

`UpstreamApiKey` is sent as the Bearer token in record mode; when empty, the
caller's own Authorization header is forwarded. `UpstreamHeaders` carries any
headers a gateway requires (OpenCode Go, for instance, rejects requests without
`x-opencode-session`).

## Usage

Fake, for a test run:

```bash
dotnet run --project src/Aimock -- --urls http://localhost:5099
curl http://localhost:5099/v1/chat/completions \
  -H "Content-Type: application/json" \
  -d '{"model":"gpt-4o-mini","messages":[{"role":"user","content":"hi"}]}'
```

Record once against a real provider (OpenCode Go example), then replay:

```bash
Aimock__Mode=record \
Aimock__UpstreamBaseUrl=https://opencode.ai/zen/go/v1 \
Aimock__UpstreamApiKey=oc_sk_... \
dotnet run --project src/Aimock -- --urls http://localhost:5099 \
  --Aimock:UpstreamHeaders:x-opencode-session=aimock-tests
# ...exercise the client, then stop the tool...

Aimock__Mode=replay dotnet run --project src/Aimock -- --urls http://localhost:5099
# same requests, same responses, zero network
```

Recorded conversations are inspectable JSON in `recordings/`. The directory is
gitignored by default: commit a fixture copy deliberately, since recorded
traffic can hold private content.

## Development

```bash
dotnet test     # 8 tests: fake determinism, replay miss, record/replay roundtrip,
                # auth and header forwarding, streaming rejection, models list
```

Layout: `src/Aimock` (the tool), `tests/Aimock.Tests` (xUnit over
`WebApplicationFactory`), `adr/` (decisions), `openspec/` (behavior specs).
