# The Responses API endpoint in all three modes (L1)

Child 4 of the `mock-fidelity` goal, and the last one. The goal: cover what
OpenAI-compatible clients actually send. Children 1 (`01-fake-streaming`),
2 (`02-fault-injection`), and 3 (`03-fake-tool-calls`) landed.

## Why

OpenAI-compatible clients are migrating to `/v1/responses`. aimock answers
only `/v1/chat/completions`, so a client built on the newer surface cannot
point at aimock at all, in any mode.

## What Changes

- `POST /v1/responses` works in all three modes:
  - `fake`: a completed Responses-shaped answer whose output message text
    names the last user input, with an id derived from the request. A
    `text.format` of `json_schema` makes that text a JSON instance
    conforming to the named schema, and `json_object` makes it a JSON
    object, reusing the existing schema walker.
  - `record`: forwards the raw body upstream, saves the exchange under the
    request hash like a chat request, and returns the real answer.
  - `replay`: looks the hash up and returns the recorded answer verbatim;
    a miss is the same loud 404 as chat.
- A `stream: true` responses request is rejected with a clear 400, the same
  stance chat completions had before child 1; streaming the Responses API
  waits for a change that needs it.

## Routing

0. **Observable behavior:** a new endpoint answers in all three modes.
1. **Undoable:** one commit reverts it; recordings are additive files.
2. **Machine-provable:** tests post responses requests in each mode and
   assert the answer shape, the echo, the schema-conforming text, the
   400 for streaming, and the record/replay roundtrip.
3. **Outside dependencies:** none. This creates the new `responses`
   capability; no document another change could break is touched.

Level: L1, inherited from the goal.

## Capabilities

**New Capabilities:**
- `responses`: the `/v1/responses` endpoint across fake, record, and
  replay.

## Impact

- `src/Aimock/FakeResponses.cs`: the responses builder and the
  responses text-format handling.
- `src/Aimock/Program.cs`: the endpoint; the record forwarder gains the
  upstream path so both endpoints share it.
- `tests/Aimock.Tests/ChatCompletionsTests.cs` (or a sibling test class):
  responses tests.
- `README.md` and `CHANGELOG.md`.

## Approval

- Gate: L1 delta spec
- Approved by: Yauhen Pyl
- Approved at: 2026-11-29
- Artifact: openspec/changes/04-responses-api/specs/responses/spec.md sha256:194b22c8275e2c5953f253b7ef58c67c7d1a88cc22303663f9a5b321405992d7
- Artifact: openspec/changes/04-responses-api/proposal.md sha256:bba2e5a97829a591b4699a81ac41a08c492fa4458f5fbe042f58c0a86de5a89b
- Words: "(none)"
