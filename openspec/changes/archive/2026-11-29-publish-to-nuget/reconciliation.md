# Reconciliation

This change moves no rows: it publishes one artifact. The equivalent of a
row count is the package chain, and it must join end to end with zero
tolerance.

## The proof

Two independent links, both required.

**1. The published bytes are the bytes the run hashed.**

```
gh api repos/ypyl/aimock/actions/runs/<run-id>/jobs \
  --jq '.jobs[].steps[] | select(.name == "Record the package hash")'
# the step summary carries: <sha256>  .tmp/pkg/Aimock.<version>.nupkg

curl -sL https://www.nuget.org/api/v2/package/Aimock/<version> -o published.nupkg
sha256sum published.nupkg
```

The two hashes must be identical. They start from the same pack, so this
is an identity check on the transport, not a rebuild.

**2. The published bytes name the commit the tag names.**

```
git rev-list -n1 aimock-v<version>            # the tagged commit
unzip -p published.nupkg Aimock.nuspec | grep -o 'commit="[0-9a-f]*"'
```

The two must be the same commit. The pack writes the repository commit into
the nuspec, so this link needs no trust in the workflow's own claims.

No rebuild is used as evidence: two packs of one version on one machine
produced `649d1e52…` and `da96ca48…` (see `rehearsal.md`), so a "rebuild and
compare" check would fail for reasons that mean nothing.

## Numbers

| Measure | Before | After |
|---|---|---|
| Packages on nuget.org with id `Aimock` | 0 (checked 2026-11-29: search 0 hits, flat container no versions) | 1 |
| Versions | 0 | 1 (`0.1.0`) |
| Licenses declared | none | MIT |
| Readmes in the package | none | 1 |
| Mismatched hashes between run and download | n/a | must be 0 |
| Mismatched commits between tag and nuspec | n/a | must be 0 |

## Tolerance

**Zero.** Either link broken means the release is not announced and the
version is unlisted; the fix ships as the next patch version. A version
that cannot be shown to be the tagged commit is not a release, it is an
unexplained package on a public feed.

## When to run it

Once per release, after the publish run finishes and before the release is
announced. The result goes in the release's archive commit, next to the run
URL.
