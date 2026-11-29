# CI runs on GitHub Actions (L0)

## Why

The repository is public at https://github.com/ypyl/aimock. The loop's push,
wait, and merge steps need a hosted runner, and every change that merged
before the remote existed needs a first CI run as its record.

## What Changes

- A GitHub Actions workflow runs the repository's whole machine check
  (invariants, node script tests, `dotnet format`, build, test) on every
  push and by hand.
- The CI block in the AGENTS.md Pipeline section: trigger, wait, status,
  logs, each a command run on this change's branch before merging.
- The Environments and Secrets facts updated: a public repository and CI
  exist; CI needs no secrets.

## Routing

0. **Observable behavior:** none. No requirement moves; the product's
   endpoints and modes are untouched. The work leaves intact all four
   chat-completions requirements in the durable spec.
1. **Undoable:** one commit deletes the workflow and empties the block.
2. **Machine-provable:** the workflow's own run on the change branch is the
   check, and it is green before the merge.
3. **Outside dependencies:** none. The human chose the provider (GitHub
   Actions) in conversation; the workflow consumes only repository files.

Level: L0. The human named the CI provider, so no stack decision is taken
here and no ADR is needed.

## Capabilities

None. `skip_specs: true`: this change moves no behavior.

## Impact

- `.github/workflows/ci.yml`: new.
- `AGENTS.md`: the CI block and two Project facts lines.
- No other artifact; the Deploy block stays empty, because nothing is
  deployed and releases stay manual.
