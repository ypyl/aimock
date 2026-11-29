# Release

How a version reaches nuget.org, and how a release is proven afterwards.
The decision is `adr/0003-publish-to-nuget.md`; the commands are in the
Deploy block of `AGENTS.md`. This page is the procedure they run.

## Cut a release

1. The trunk tip is green: the CI run for the commit being released
   passed.
2. In `CHANGELOG.md`, rename `## Unreleased` to `## aimock-v<semver>` and
   leave a fresh empty `## Unreleased` above it.
3. Commit that on trunk as `chore: release`. It ships code that already
   merged, changes no behavior, and takes no branch and no trailers.
4. Tag the trunk tip and push the tag:

   ```bash
   git tag aimock-v<semver>
   git push origin aimock-v<semver>
   ```

5. Watch the publish run:

   ```bash
   gh run watch --exit-status $(gh run list --workflow publish.yml --limit 1 \
     --json databaseId --jq '.[0].databaseId')
   ```

6. Wait for the gallery to serve it. A new package id is validated first;
   0.1.0 took about three minutes:

   ```bash
   curl -s -o /dev/null -w '%{http_code}\n' -L \
     https://www.nuget.org/api/v2/package/Aimock/<semver>
   ```

7. Prove it installs:

   ```bash
   bash scripts/smoke.sh <semver>
   ```

8. Run the reconciliation below and record the result.

The tag is the point of no return. After step 5 returns `201 Created`, the
version is spent: nuget.org will not delete it, and it can never carry
other content. A mistake ships as the next patch version.

## Reconciliation

Two links, both required, and a correction that cost a release to learn.

### Link 1: the published content is the content that was built

**Do not compare the two packages' hashes.** nuget.org appends a
`.signature.p7s` entry with its own repository signature, so the published
package is never byte-identical to the one that was pushed. The 0.1.0
release showed this: the run hashed `f9dc0164…`, the gallery served
`5caedcf2…`, and the only added entry was the signature.

Compare the entries instead. Download the published package and the run's
artifact (the publish workflow attaches the exact bytes it pushed), strip
the signature, and compare every remaining entry:

```bash
version=<semver>
run=<run-id>
gh run download "$run" --name "aimock-uploaded-$version" --dir .tmp/up
curl -sL "https://www.nuget.org/api/v2/package/Aimock/$version" -o .tmp/pub.nupkg

rm -rf .tmp/a .tmp/b && mkdir -p .tmp/a .tmp/b
(cd .tmp/a && unzip -qo ../up/Aimock.$version.nupkg)
(cd .tmp/b && unzip -qo ../pub.nupkg)
rm -f .tmp/b/.signature.p7s

diff -r .tmp/a .tmp/b
```

An empty `diff` is the pass. A difference outside `.signature.p7s` means
the gallery serves something the run did not build: unlist the version and
stop.

The `diff` also catches the metadata case, because `Aimock.nuspec` is one
of the entries.

### Link 2: the published package names the tagged commit

The pack writes the repository commit into the nuspec, so this needs no
trust in the workflow's own claims:

```bash
git rev-list -n1 "aimock-v$version"
unzip -p .tmp/pub.nupkg Aimock.nuspec | grep -o 'commit="[0-9a-f]*"'
```

The two must be the same commit.

### What the 0.1.0 release proved

| Link | Result |
|---|---|
| Tag `aimock-v0.1.0` is commit `0f8bdfe` | yes |
| Published nuspec carries `commit="0f8bdfe…"` | yes |
| Published package byte-identical to the upload | **no, by design**: `.signature.p7s` added by nuget.org |
| `smoke.sh 0.1.0` installed from nuget.org and answered | yes |

## If it goes wrong

- **Publishing fails with 401** from the token exchange: the policy fields
  do not match the repository, the workflow file name, or the environment.
  Nothing was published; fix the policy and re-run the workflow by hand
  with the version input.
- **Publishing says the version exists**: the version is spent. Ship the
  next patch version.
- **The release is wrong**: unlist it, fix, publish the next patch
  version. The `Rollback` command in `AGENTS.md` unlists; nothing can
  delete.
