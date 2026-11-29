# Fake mode streams chunked responses (L1)

Child 1 of the `mock-fidelity` goal. The goal: cover what OpenAI-compatible
clients actually send, so fake mode is usable for the full surface and not
just the simplest calls. The expected children, in landing order:

1. `01-fake-streaming` (this change): fake mode answers `stream: true` with
   server-sent events instead of rejecting it.
2. `02-fault-injection`: fake mode can answer with the errors clients must
   survive: 429, 500, malformed JSON.
3. `03-fake-tool-calls`: a request carrying tools gets a tool call answer,
   and the turn after a tool result gets a plain answer.
4. `04-responses-api`: the `/v1/responses` endpoint in fake, record, and
   replay.

Out of scope for the goal: other providers (Anthropic, Gemini, and the rest),
multimedia endpoints, MCP/A2A/AG-UI protocols, vector stores, and timing
simulation. aimock stays one OpenAI-shaped service.

## Why

Fake mode rejects `stream: true` with a 400. Most chat clients stream, so any
test of a real UI or agent loop cannot use fake mode and must record and
replay instead, pinning conversations that fake mode should own.

## What Changes

- Fake mode answers a `stream: true` chat-completions request with a
  `text/event-stream` of OpenAI chunk events: a role event, one event per
  piece of the same content a non-streaming request would get, a finish
  event, and the `[DONE]` sentinel.
- `stream_options.include_usage` adds a usage event with empty choices before
  the sentinel, matching OpenAI's protocol.
- The blanket 400 for streaming is gone. Record mode proxies a streaming
  request like any other (the raw body is saved and returned, without
  pacing); replay mode returns a recorded stream verbatim.
- The response id is derived from the request hash, the same as the
  non-streaming answer.

## Routing

0. **Observable behavior:** streaming requests get chunked events instead of
   a 400.
1. **Undoable:** one commit reverts it; no data moves, no published contract
   changes.
2. **Machine-provable:** tests post `stream: true`, parse the event stream,
   and assert the chunk shapes, the reassembled content, the sentinel, and
   the usage event.
3. **Outside dependencies:** none. This extends the existing
   `chat-completions` capability; no document another change could break is
   touched.

Level: L1, inherited from the goal.

## Capabilities

**Modified Capabilities:**
- `chat-completions`: adds streaming behavior to fake mode.

## Impact

- `src/Aimock/FakeResponses.cs`: a stream builder next to the completion
  builder; `src/Aimock/Program.cs`: the endpoint branches on `stream` in
  fake mode and stops rejecting it elsewhere.
- `tests/Aimock.Tests/ChatCompletionsTests.cs`: streaming tests.
- `README.md` and `CHANGELOG.md`.

## Approval

- Gate: L1 delta spec
- Approved by: Yauhen Pyl
- Approved at: 2026-11-29
- Artifact: openspec/changes/01-fake-streaming/specs/chat-completions/spec.md sha256:e5258d1e71e36dd0f8f0c3bf8aae90d348a7bda2c502656f1df245cb609c0ffa
- Artifact: openspec/changes/01-fake-streaming/proposal.md sha256:b8a6ad91a4b982d26d2fba21c9898ee14a8a630ec310a04c500b2354a7e68685
- Words: "(none)"
