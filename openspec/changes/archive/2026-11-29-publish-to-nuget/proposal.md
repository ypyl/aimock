# Publish the Aimock package to nuget.org (L3)

## Why

The library packs, but nobody can install it: nothing is on a feed, so the
only way to use aimock in-process is to clone this repository. Publishing
is the step the repository has deliberately deferred, because nuget.org
does not delete published packages.

## What Changes

- A `publish.yml` workflow publishes `Aimock` to nuget.org when an
  `aimock-v*` tag is pushed, or by hand with a version input. It uses
  trusted publishing: GitHub OIDC in, one-hour nuget.org key out, no stored
  secret.
- The package version comes from the tag. The first release is `0.1.0`.
- The repository gains a `LICENSE` (MIT); the csproj declares the license
  expression and packs the README as the package readme.
- `ARCHITECTURE.md` is created: the C4 context and container views, with
  nuget.org as an external system and the trusted-publishing trust
  boundary on it.
- The Deploy block in `AGENTS.md` is filled, so a release has a recorded
  Release, Deploy, Smoke, and Rollback.

## Routing

0. **Observable behavior:** a consumer can install `Aimock` from nuget.org
   and mount the endpoints. The `embedding` capability gains that promise.
1. **Undoable:** no. A published version cannot be deleted, and its number
   can never carry different content.
2. **Machine-provable:** the publish workflow's own run on a tag publishes
   the package, and the package hash can be compared with the CI artifact;
   the rehearsal proves packing, consuming from a feed, and the unlist
   command before the first push.
3. **Outside dependencies:** the package id and its versions on nuget.org
   are a published contract that cannot be retracted. The trusted-publishing
   policy in `adr/0003-publish-to-nuget.md` holds the decision; the
   `embedding` spec holds the behavior.

Level: L3, because a published version cannot be undone.

## Capabilities

**Modified Capabilities:**
- `embedding`: adds the promise that a release is installable from the
  public gallery, and that the installed package serves the endpoints.

## Impact

- `.github/workflows/publish.yml` (new), `LICENSE` (new),
  `src/Aimock/Aimock.csproj` (license and readme), `ARCHITECTURE.md` (new),
  `AGENTS.md` Deploy block, `README.md`, `CHANGELOG.md`, `adr/README.md`.
- Evidence in this folder: `rehearsal.md`, `rollback.md`,
  `reconciliation.md`.

## Approval

- Gate: L3 ADR
- Approved by: Yauhen Pyl
- Approved at: 2026-11-29
- Artifact: adr/0003-publish-to-nuget.md sha256:c51ded4395f92bc9260250e150880b062f19c85ac62090b0961decf569fc7dfe
- Artifact: openspec/changes/publish-to-nuget/proposal.md sha256:cfe4cd8fd844185abfbb3c4777788a52f8d097ddb74cfc4d963d0767a7f768c0
- Words: "(none)"
- Gate: L3 delta spec (rev 2; supersedes rev 1 of this gate, whose
  scenarios said a tag publishes a version, which the suite cannot prove)
- Approved by: Yauhen Pyl
- Approved at: 2026-11-29
- Artifact: openspec/changes/publish-to-nuget/specs/embedding/spec.md sha256:90c6b27861bda3662f49b10191b8bae1c3c95370d9f7de84a0df5ec62a47782f
- Artifact: openspec/changes/publish-to-nuget/proposal.md sha256:cfe4cd8fd844185abfbb3c4777788a52f8d097ddb74cfc4d963d0767a7f768c0
- Words: "(none)"
- Gate: L3 delta spec (rev 2, scenarios rewritten to what the suite can prove)
- Approved by: Yauhen Pyl
- Approved at: 2026-11-29
- Artifact: openspec/changes/publish-to-nuget/specs/embedding/spec.md sha256:90c6b27861bda3662f49b10191b8bae1c3c95370d9f7de84a0df5ec62a47782f
- Artifact: openspec/changes/publish-to-nuget/proposal.md sha256:cfe4cd8fd844185abfbb3c4777788a52f8d097ddb74cfc4d963d0767a7f768c0
- Words: "(none)"
- Gate: L3 evidence (rehearsal, rollback, reconciliation)
- Approved by: Yauhen Pyl
- Approved at: 2026-11-29
- Artifact: adr/0003-publish-to-nuget.md sha256:c51ded4395f92bc9260250e150880b062f19c85ac62090b0961decf569fc7dfe
- Artifact: openspec/changes/publish-to-nuget/proposal.md sha256:cfe4cd8fd844185abfbb3c4777788a52f8d097ddb74cfc4d963d0767a7f768c0
- Artifact: openspec/changes/publish-to-nuget/specs/embedding/spec.md sha256:90c6b27861bda3662f49b10191b8bae1c3c95370d9f7de84a0df5ec62a47782f
- Artifact: openspec/changes/publish-to-nuget/design.md sha256:31831902488f69243f0a90b4db5d177d0925902a310c4639196ac2db61a599b6
- Evidence read before approval, hashed here because the gate page does not render these files:
  - openspec/changes/publish-to-nuget/rehearsal.md sha256:0116e48e40b5e5b8cc97170cb561ae3fcb3e5e1e87ea980e10fd1e7d2509f948
  - openspec/changes/publish-to-nuget/rollback.md sha256:dfbb43227acbfdd8a7407e41a0590a68d7c9ed41b7438c0cad9af380d45dbb43
  - openspec/changes/publish-to-nuget/reconciliation.md sha256:ae9e8104591aa9a64524aa8981dbd215f269d0f4ac71bcad01d90aa159b641c9
- Words: "(none)"
