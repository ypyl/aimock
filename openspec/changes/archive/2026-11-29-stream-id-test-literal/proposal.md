# The stream-id test says what the scenario says (L0)

## Why

The review of child `01-fake-streaming` closed its one Should-fix in the
feat commit: the response id now hashes the request without its transport
flags, so streaming and non-streaming forms of one conversation share an
id. The test that proves the scenario does not quite say what the scenario
says: the durable spec pins "the same request body is sent twice, once
with `stream` true and once with `stream` false", but the test's second
request omits the field instead of sending `stream: false`. The behavior
is the same either way; the proof should be exact.

## What Changes

- The stream-id test's second request sends `stream: false` explicitly, the
  way the durable scenario words it. No product code changes; the
  canonicalization is untouched and already shipped.

## Routing

0. **Observable behavior:** none moves. The requirements left intact:
   "Fake mode streams chunked events for streaming requests" and
   "Fake mode answers are deterministic", both in the durable
   `chat-completions` spec.
1. **Undoable:** one commit reverts a test edit.
2. **Machine-provable:** `dotnet test` runs the test against the shipped
   canonicalization and fails if the ids ever diverge.
3. **Outside dependencies:** none.

Level: L0, all four answers benign.

## Capabilities

None. `skip_specs: true`: this change moves no behavior.

## Impact

- `tests/Aimock.Tests/ChatCompletionsTests.cs`: one test body.
