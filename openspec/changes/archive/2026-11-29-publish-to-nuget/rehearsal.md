# Rehearsal

Ran on 2026-11-29 on the maintainer's Windows machine (Git Bash), .NET SDK
10.0.404, at commit `55ac7ef` with the change applied. The rehearsal
replaces nuget.org with a local folder feed, which is the closest thing
that exists before the first publish: nothing can rehearse the real OIDC
exchange without the policy, and nothing can rehearse a real publish
without spending a version.

## What was rehearsed, in order

**1. Pack the release version.**

```
$ dotnet pack src/Aimock -c Release -p:Version=0.1.0 --output .tmp/pkg
Successfully created package '.tmp/pkg/Aimock.0.1.0.nupkg'
```

Contents, 7 entries: `Aimock.nuspec`, `LICENSE`, `README.md`,
`lib/net10.0/Aimock.dll`, plus the package plumbing. The nuspec carries
`<license type="expression">MIT</license>`, `<readme>README.md</readme>`,
and `<repository type="git" url="https://github.com/ypyl/aimock"
commit="55ac7efa2073a9d45c4a2ca1243d9b4c6835280b" />`.

**2. Push to a feed.**

```
$ dotnet nuget push Aimock.0.1.0.nupkg --source .tmp/feed
Your package was pushed.
```

**3. Install it into a consumer that never references the repository.**

```
$ dotnet new web -o app
$ dotnet add package Aimock --version 0.1.0 --source .tmp/feed
info : Package 'Aimock' is compatible with all the specified frameworks
info : PackageReference for package 'Aimock' version '0.1.0' added
log  : Restored .tmp/consumer/app/app.csproj (in 277 ms).
```

`Program.cs` was three lines: `AddAimock()`, `MapAimock()`, `Run()`.

**4. Serve through it.**

```
$ curl -s -X POST http://127.0.0.1:5199/v1/chat/completions \
    -d '{"model":"gpt-4o-mini","messages":[{"role":"user","content":"rehearsal ping"}]}'
{"id":"chatcmpl-7951472e0e0d5d17","object":"chat.completion", ... ,
 "content":"This is a fake response from aimock. Last user message: rehearsal ping" ...}

$ curl -s http://127.0.0.1:5199/healthz
{"mode":"fake"}
```

**5. The same thing as a repeatable script.** `bash scripts/smoke.sh
0.1.0 <feed>` did steps 3 and 4 in 26 seconds and exited 0:

```
smoke: Aimock 0.1.0 from .../.tmp/feed
smoke: healthz {"mode":"fake"}
smoke: chat    {"id":"chatcmpl-0e3d61ea9b763cea","object":"chat.completion", ...
smoke: ok
```

**6. The rollback command, against the same feed.**

```
$ dotnet nuget delete Aimock 0.1.0 --source .tmp/feed --non-interactive
Aimock 0.1.0 was deleted successfully.
```

**7. The unused tag shape, created and dropped.**

```
$ git tag aimock-v0.0.0-rehearsal && git tag --list 'aimock-v*'
aimock-v0.0.0-rehearsal
$ git tag -d aimock-v0.0.0-rehearsal
$ git tag --list 'aimock-v*' | wc -l
0
```

## Counts

| Measure | Before | After |
|---|---|---|
| Packages on the rehearsed feed | 0 | 1 |
| Versions of `Aimock` | 0 | 1 |
| Consumer requests served from the installed package | 0 | 2 (chat, healthz) |
| Tags left behind | 0 | 0 |

## What differed from production

- **A folder feed deletes; nuget.org unlists.** Step 6 printed "deleted"
  because a folder feed removes the file. nuget.org's delete endpoint
  unlists, and the version stays restorable by exact version. The command
  shape is the same.
- **No OIDC exchange.** `NuGet/login@v1` was not exercised: it needs the
  trusted-publishing policy to exist and a GitHub-hosted runner. The
  workflow's login step is the documented shape from Microsoft's trusted
  publishing guide, and it fails loudly (401 from the token endpoint) if
  the policy fields do not match.
- **The pack is not byte-reproducible.** Two packs of version 0.1.0 on
  this machine produced different SHA-256 hashes (`649d1e52…` and
  `da96ca48…`) because the nupkg embeds file timestamps. This is why
  `reconciliation.md` chains the run's hash to the downloaded bytes
  instead of promising a rebuild that matches.
- **Timing.** A folder feed install is local; nuget.org has replication
  delay after a push, so the smoke step runs after the gallery reports the
  version, not immediately after the push returns.
