# Fake mode injects faults on demand (L1)

Child 2 of the `mock-fidelity` goal. The goal: cover what OpenAI-compatible
clients actually send, so fake mode is usable for the full surface. Child 1
(`01-fake-streaming`) landed; this is the second of four children, and the
next two are `03-fake-tool-calls` and `04-responses-api`.

## Why

Fake mode always answers 200 with a healthy body. The retry, backoff, and
error-handling paths every OpenAI client carries are untestable against it:
a test that wants to see its client survive a 429 or a 500 has no way to ask
for one.

## What Changes

- Two new settings: a fault rate (0 to 1, default 0, off) and a fault kind
  (`cycle`, `429`, `500`, or `malformed`, default `cycle`).
- In fake mode, a chat-completions request whose rate check trips gets the
  configured fault instead of an answer: a 429 with a
  `Retry-After: 1` header and an OpenAI-shaped rate-limit body, a 500 with
  a server-error body, or a 200 whose body is not valid JSON.
- Faults are deterministic: the rate check and the cycle position come from
  the request hash, so the same request always gets the same fault.
- Rate 0 keeps today's behavior exactly; record and replay never fault.

## Routing

0. **Observable behavior:** fake mode can answer with errors when
   configured to.
1. **Undoable:** one commit reverts it; no data moves, no published contract
   changes.
2. **Machine-provable:** tests set the rate and assert the status, body,
   and header for each fault kind, and that rate 0 answers normally.
3. **Outside dependencies:** none. This extends the existing
   `chat-completions` capability.

Level: L1, inherited from the goal.

## Capabilities

**Modified Capabilities:**
- `chat-completions`: adds deterministic fault injection to fake mode.

## Impact

- `src/Aimock/AimockOptions.cs`: two new settings.
- `src/Aimock/Program.cs`: the fault check in the fake branch.
- `tests/Aimock.Tests/ChatCompletionsTests.cs`: fault tests.
- `README.md` and `CHANGELOG.md`.

## Approval

- Gate: L1 delta spec
- Approved by: Yauhen Pyl
- Approved at: 2026-11-29
- Artifact: openspec/changes/02-fault-injection/specs/chat-completions/spec.md sha256:4b7a08662ebcd685fffefd9c308bdded5036f3f2d7d2a55df31a623bac8cc26e
- Artifact: openspec/changes/02-fault-injection/proposal.md sha256:dcb7f1d08776ce48c92fe9f3ec4e216bbc29e06ad3d521fc6af674d7f63dec55
- Words: "(none)"
