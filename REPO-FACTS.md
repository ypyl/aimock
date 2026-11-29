# Repo facts

Operational facts confirmed in this repository. Not instructions. A fact names
its evidence, and it is removed when the repository contradicts it.

Rules:

- A fact is recorded with the evidence that produced it: what was tried, what
  happened, and the date. One run is enough here. Two confirmations are needed
  before a fact becomes a rule, or moves to Project facts.
- A fact never overrides `AGENTS.md`, a spec, or a gate. If it would, it is a
  decision, not a fact.
- A stable command moves to `AGENTS.md` Project facts and leaves this file.
- Keep this file under about 80 lines. Prune before adding.

## Commands

- `dotnet test` from the repo root builds and runs the 8-test suite; confirmed
  2026-11-29 on the .NET 10.0.404 SDK.

## Environment

- .NET SDK 10.0.404 is installed and builds the solution; confirmed 2026-11-29.
- OpenCode Go serves OpenAI-style `/v1/chat/completions` and `/v1/models` at
  `https://opencode.ai/zen/go/v1` with `Authorization: Bearer oc_sk_...`, and
  rejects POSTs without an `x-opencode-session` header with 400 `MissingSessionID`;
  verified with a live call 2026-11-29 (the pay-as-you-go `zen/v1` path instead
  answered 402 for the same key).
- A record-then-replay roundtrip against `deepseek-v4.1-flash` returned
  byte-identical responses; confirmed 2026-11-29.

## Generated files

- `dotnet run --project src/Aimock` resolves relative paths like
  `recordings/` against the project directory, not the repo root; observed
  2026-11-29. Use an absolute `Aimock:RecordingsPath` when it matters.
