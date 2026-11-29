# Fill the project facts (L0)

## Why

`AGENTS.md` still holds the template placeholder under **What this is**, and
Project facts are empty. The contract treats the repository as a template while
that is true, so routing a feature change is blocked. The product itself exists
(the service, ADR 0001, README, confirmed commands in REPO-FACTS); only the
paperwork is missing. The human answered the open facts on 2026-11-29: template
origin unknown, `dotnet format --verify-no-changes` as lint, no secrets in the
repository, GitHub Actions for CI/CD later.

## What Changes

- Fill **What this is** with the product paragraph.
- Fill Project facts from the human's answers and the confirmed commands in
  REPO-FACTS. Template origin is recorded as unknown rather than guessed.
- No code, config, endpoint, or spec changes. The CI and Deploy blocks stay
  empty because GitHub Actions is planned but does not exist yet.

## Routing

0. **Observable behavior:** none moves. No requirement changes; durable specs
   are empty and this change neither creates nor moves one.
1. **Undoable:** one commit reverts everything; it touches only AGENTS.md.
2. **Machine-provable:** `scripts/verify.sh` fails while Project facts are
   unfilled and passes after; `dotnet test` is unchanged at 8 passing.
3. **Outside dependencies:** none. AGENTS.md facts are instructions to the
   agent, consumed by nothing outside this repository.

## Capabilities

None. `skip_specs: true`: this change moves no behavior.

## Impact

- `AGENTS.md`: What this is, Project facts.
- No other artifact.
