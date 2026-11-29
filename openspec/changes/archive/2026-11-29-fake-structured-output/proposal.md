# Fake mode answers structured output requests (L1)

## Why

Fake mode ignores `response_format`. A client that asks for a JSON-schema
answer receives aimock's plain-text echo, which fails the moment the client
parses the assistant message as JSON. Tests of structured-output clients cannot
use fake mode; they must record and replay, pinning conversations that should
not need pinning.

## What Changes

- Fake mode inspects `response_format` in a chat-completions request:
  - `type: "json_schema"`: the assistant message content becomes a JSON string
    that conforms to the request's schema. Every required property is present
    with a value of the declared type, nested objects are filled recursively,
    arrays carry one conforming item, and enum properties carry one of the
    declared values.
  - `type: "json_object"`: the assistant message content becomes a JSON object
    string.
  - Absent or any other `type`: the echo answer is unchanged.
- Record and replay modes are untouched; they stay byte-exact.
- The new `chat-completions` capability spec also records the existing fake
  behavior (the echo and the deterministic id), which the durable specs do not
  yet carry.

## Routing

0. **Observable behavior:** fake mode returns schema-conforming JSON for
   structured output requests instead of the plain echo.
1. **Undoable:** one commit reverts it; no data moves, no published contract
   changes.
2. **Machine-provable:** tests post a request with a strict schema, parse the
   assistant message content back, and assert required properties, types, and
   enum membership.
3. **Outside dependencies:** none. aimock's durable specs are empty, so no
   document another change could break is touched. The OpenAI wire shape is
   mimicked, not published by us.

Level: L1, the highest any answer justifies.

## Capabilities

**New Capabilities:**
- `chat-completions`: what the chat-completions endpoint does in fake mode,
  now including structured output answers.

**Modified Capabilities:** none.

## Impact

- `src/Aimock/FakeResponses.cs` and one new source file for the schema walker.
- `tests/Aimock.Tests/ChatCompletionsTests.cs`: new tests, one per scenario.
- `README.md` fake-mode description and `CHANGELOG.md` under Unreleased.
- No new dependency. Bogus was considered and rejected in conversation: it
  fakes typed .NET objects, not JSON schemas, and its randomness breaks the
  determinism tests rely on. The design records the alternative.

## Approval

- Gate: L1 delta spec
- Approved by: Yauhen Pyl
- Approved at: 2026-11-29
- Artifact: openspec/changes/fake-structured-output/specs/chat-completions/spec.md sha256:e0dca677d2e0cc6fac8d0b2429a6c8434689cc800dae9ec493095f50765bcc2b
- Artifact: openspec/changes/fake-structured-output/proposal.md sha256:a8bd7abd3b8457bdbbce6232778b11e1c9fe7f78748f5ac70325b737b36b67a1
- Words: "(none)"
