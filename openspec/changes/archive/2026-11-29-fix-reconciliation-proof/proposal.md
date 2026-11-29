# The reconciliation proof checks what can actually hold (L0)

## Why

The `publish-to-nuget` evidence told the next release to compare the
uploaded package's hash with the downloaded package's hash, and to treat a
difference as a failed release. The 0.1.0 release proved that check cannot
pass: the run's hash was `f9dc0164…`, the downloaded file's was
`5caedcf2…`. The cause is not a leak or a tampered package. nuget.org
appends a `.signature.p7s` entry with its own repository signature, so the
published bytes are never the uploaded bytes. The second link held exactly:
the tag `aimock-v0.1.0` is commit `0f8bdfe`, and the published nuspec
carries `commit="0f8bdfe…"`.

Left as it is, the next release either fails a check that cannot pass or,
worse, gets its check loosened in a hurry by someone who does not know why
it failed.

## What Changes

- The publish workflow uploads the exact `.nupkg` it pushed as a run
  artifact, so a later check has the uploaded bytes to compare against.
- `REPO-FACTS.md` records the signing behaviour with the evidence from the
  0.1.0 release.
- `docs/release.md` holds the release procedure, including the corrected
  reconciliation: compare every entry except `.signature.p7s`, and compare
  the nuspec's `commit` with the tag. `README.md` points at it.

## Routing

0. **Observable behavior:** none. The package, its endpoints, and its
   published contents are unchanged; this changes how a release is
   verified. The requirements left intact are all four in
   `openspec/specs/embedding/spec.md`.
1. **Undoable:** one commit reverts it; the already-published 0.1.0 is not
   touched or re-published.
2. **Machine-provable:** the workflow's next run either attaches the
   artifact or fails; `scripts/check-change.sh` checks the facts file, and
   the corrected proof is run against the existing 0.1.0 package as its
   demonstration.
3. **Outside dependencies:** none. No version is published by this change,
   so no spent version and no retracted contract.

Level: L0, all four answers benign.

## Capabilities

None. `skip_specs: true`: this change moves no behavior.

## Impact

- `.github/workflows/publish.yml`, `REPO-FACTS.md`, `docs/release.md`
  (new), `README.md`.
- No change to the package, the specs, or the published 0.1.0.
