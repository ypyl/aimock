# Threat Model

Publishing adds one trust boundary: nuget.org accepting a token from this
repository. This is a short model of it, not a full review.

## What crosses the boundary

- **Outbound:** a GitHub OIDC token minted for repository `ypyl/aimock`,
  workflow `publish.yml`, environment `nuget`, exchanged at
  `api.nuget.org` for a one-hour API key, then a `.nupkg` and that key.
- **Inbound:** nothing returns to the build except the key. The published
  package flows to consumers, not back to us.

## Assets

| Asset | Why it matters |
|---|---|
| The `Aimock` package id on nuget.org | Whoever controls it can ship code that developers install. This is the crown jewel. |
| The one-hour API key | Usable only while valid, and only for this package per the policy. |
| The repository workflow files | A change to `publish.yml` changes what gets shipped under our name. |
| Package content | Code runs in consumers' test hosts. |

## Threats and mitigations

| Threat | Mitigation |
|---|---|
| A stolen key republishes a malicious version | No long-lived key exists. The key lives one hour, is minted per workflow run, and its policy is bound to owner, repo, workflow file, environment, and package glob. |
| A fork or pull request publishes | The policy matches repository and workflow file; a fork's OIDC token names the fork, so the exchange fails. Pull requests from forks get no `id-token` for this environment. |
| An unreviewed commit ships because it merged | Merging to trunk ships nothing: publishing is triggered by a version tag, cut deliberately after the loop. |
| Someone edits the workflow to publish something else | The edit is a commit on a change branch, behind the same gates and the review; and the workflow file name is pinned in the policy, so renaming it stops publishing until the human updates the policy. |
| The `nuget` environment has no approval, so any merge-triggered run could publish | The trigger is a tag push, not a merge. If a stronger gate is wanted, a required reviewer on the `nuget` environment adds one without touching this repository. |
| A version number is spent by a bad push | Cannot be undone. Mitigation is procedural: the tag is cut only after CI is green on trunk, and the fix ships as the next patch version. |
| Package content differs from the tagged commit | The workflow verifies, packs from the checkout of the tag, and the archive records the run URL and package hash; `reconciliation.md` proves the hashes match. |
| The package readme or license is missing, so consumers cannot tell what they install | MIT license file, `PackageLicenseExpression`, and the README packed as the package readme. |

## Accepted risks

- **A spent version cannot be retracted.** Accepted by the nature of
  nuget.org; the ADR records it and the release procedure keeps the tag
  behind green CI.
- **The `nuget` environment has no required reviewer.** Accepted for the
  first release: the trigger is a deliberate tag, and adding a reviewer is
  a settings change that needs no repository edit. Revisit if a second
  maintainer gains push access.

## What this change does not touch

Auth, input handling, crypto, file paths in the product, personal data.
The package contains the code that already exists; nothing new is served.
