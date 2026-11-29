# Fake mode answers tool requests with a tool call (L1)

Child 3 of the `mock-fidelity` goal. The goal: cover what OpenAI-compatible
clients actually send. Children 1 (`01-fake-streaming`) and 2
(`02-fault-injection`) landed; the last child is `04-responses-api`.

## Why

Fake mode answers every request with plain text. A client that declares
tools, which is every agent framework, needs an answer carrying a tool call
to run its loop, and a tool loop needs the turn after a tool result to end
in plain text. Neither is possible in fake mode today, so agent code paths
cannot be tested without recorded fixtures.

## What Changes

- In fake mode, a request that declares tools and whose conversation does
  not end with a tool result gets an assistant message carrying one tool
  call for the first declared tool: its arguments are a JSON instance that
  conforms to the tool's parameters schema, and the finish reason is
  `tool_calls`.
- The turn after a tool result gets a plain answer: the finish reason is
  `stop` and the message carries no tool calls.
- A streaming request with tools carries the whole tool call in one chunk
  event, then a finish event with `tool_calls`, then the sentinel.
- The tool call id is derived from the request, so it is deterministic.
- Structured output takes precedence over the echo, and tools take
  precedence over both when the loop needs a tool call.

## Routing

0. **Observable behavior:** tool-carrying requests get tool-call answers in
   fake mode.
1. **Undoable:** one commit reverts it; no data moves, no published contract
   changes.
2. **Machine-provable:** tests declare a tool with a parameters schema and
   assert the returned tool call name, the schema-conforming arguments, the
   finish reasons, and the plain answer after a tool result.
3. **Outside dependencies:** none. This extends the existing
   `chat-completions` capability.

Level: L1, inherited from the goal.

## Capabilities

**Modified Capabilities:**
- `chat-completions`: adds tool-call answers to fake mode.

## Impact

- `src/Aimock/FakeResponses.cs`: the tool-call branch in both builders.
- `tests/Aimock.Tests/ChatCompletionsTests.cs`: tool-call tests.
- `README.md` and `CHANGELOG.md`.

## Approval

- Gate: L1 delta spec
- Approved by: Yauhen Pyl
- Approved at: 2026-11-29
- Artifact: openspec/changes/03-fake-tool-calls/specs/chat-completions/spec.md sha256:5f0ee1082ae17ffbaf430577bc91d911f2dc61f50b4eb6cff540f0783163a23f
- Artifact: openspec/changes/03-fake-tool-calls/proposal.md sha256:a8b6705feccf4d3d05d20208c01c4e7909c2a6bb7ce7b894f204d83bbb390cd4
- Words: "(none)"
