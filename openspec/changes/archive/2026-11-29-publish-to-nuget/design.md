# Design

The decision is `adr/0003-publish-to-nuget.md`. This is the change-local
approach.

## Context

`src/Aimock` packs today with no version, no license, and no readme. CI
packs with `-p:Version=0.0.0-dev` and attaches the artifact. The Deploy
block in `AGENTS.md` is empty, so a release has no recorded procedure.

## Goals / Non-Goals

**Goals:**

- One command publishes a release: push the tag.
- No stored credential for the feed.
- The published bytes are the tag's bytes, provable by hash.

**Non-Goals:**

- Symbol packages, source link, or signed packages. Each is its own
  decision with its own cost.
- A scheduled or merge-triggered release. Publishing stays a deliberate
  act.
- Publishing companion packages. The policy glob is the package id.

## Decisions

**Tag-driven version.** `aimock-v<semver>` is the release unit; the
workflow strips the prefix into `-p:Version`. Nothing else can set the
version on a release run, so a package cannot claim a version no tag
names. The hand-run path takes an explicit version input for re-running a
failed publish of a version that already has a tag.

**Trusted publishing, not a stored key.** Policy fields are pinned to the
repository, the workflow file name, the `nuget` environment, and the
package glob. `NuGet/login@v1` exchanges the OIDC token for a one-hour
key immediately before the push, so the key cannot outlive the job.

**Verify before pack, in the same job.** The publish job runs
`bash scripts/verify.sh` first, so a red tree cannot publish even if the
tag points at a commit that went green earlier and broke since. Cheap and
it makes the tag's claim true at push time.

**`--skip-duplicate`.** A re-run of the hand trigger for an existing
version is a no-op rather than a red job, because the version is already
spent and there is nothing to fix by failing again.

**LICENSE at the root, expression in the csproj.** MIT, one file,
declared by expression so the package carries no license file bloat. The
README is packed as the package readme, so the gallery page explains what
the package does.

**Release is a trunk-only commit.** `CHANGELOG.md`'s Unreleased section is
renamed to the version and the tag is cut from that tip, per `AGENTS.md`
**Cutting a release**. The tag never points inside a change branch.

## Risks / Trade-offs

- [The first push is irreversible] → Rehearsal proves packing, feed
  install, and the unlist command first; the evidence gate precedes the
  tag.
- [The environment has no required reviewer] → Accepted in
  `threat-model.md`; the trigger is a deliberate tag.
- [Workflow file rename silently breaks publishing] → The policy names
  the file; a rename fails the key exchange with a clear 401, and the
  rollback section names the fix.
