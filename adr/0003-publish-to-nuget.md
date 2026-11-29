# 0003. Publish the Aimock package to nuget.org with trusted publishing

- Status: Accepted
- Date: 2026-11-29

## Context

The `Aimock` library packs and is attached to every CI run as an artifact,
but a consumer cannot install it: nothing is published. Publishing is the
one step the repository deliberately left to the human, because nuget.org
does not delete published packages. It supports unlisting and deprecating
only; permanent deletion is a NuGet-team exception for abuse. A version,
once pushed, is spent: the number can never carry different content.

The `Aimock` id is unclaimed on nuget.org (checked 2026-11-29: search
returned 0 hits, the flat container had no versions). The npm registry
carries CopilotKit's unrelated `@copilotkit/aimock`, which shares the name
in a different ecosystem.

The package has no license: the repository carries no `LICENSE` file and
the csproj claims no license, which is not acceptable for a public package.

## Decision

We will publish `Aimock` to nuget.org from GitHub Actions using **trusted
publishing**, with no long-lived API key anywhere:

- A trusted-publishing policy on nuget.org names repository owner `ypyl`,
  repository `aimock`, workflow file `publish.yml`, environment `nuget`,
  and the package glob `Aimock`.
- The publish workflow runs on an `aimock-v*` tag push, or by hand with a
  version input. Its job requests a GitHub OIDC token, exchanges it with
  `NuGet/login@v1` for a one-hour key, packs, and pushes with
  `--skip-duplicate`.
- The version comes from the tag, never from a file: `aimock-v0.1.0`
  publishes `0.1.0`. The first release is `aimock-v0.1.0`.
- The package is licensed **MIT**, and the repository gains a `LICENSE`
  file. The csproj declares `PackageLicenseExpression` and packs the
  repository README as the package readme.

Scope changes do not need a policy edit: a new version of the same package
rides the existing policy. A new package id would need a new glob.

## Consequences

- A consumer can `dotnet add package Aimock` and mount the endpoints.
- The first push spends version `0.1.0` permanently. A mistake after it
  cannot be deleted; it can be unlisted, and its fix ships as `0.1.1`.
- The trusted-publishing policy is a new trust boundary: nuget.org accepts
  a token minted for this repository, this workflow file, and this
  environment. Changing the workflow file name or the environment breaks
  publishing until the policy is updated, which is a deliberate speed bump.
- The publish job needs `id-token: write`. That permission is scoped to the
  publish job and to the `nuget` environment, not to the repository.
- No secret is stored in the repository or in GitHub settings. Rotating the
  nuget.org account's credentials does not touch this pipeline.
- Publishing adds nuget.org as an external system, so `ARCHITECTURE.md`
  gains it and the trust boundary on the context view.

## Alternatives

- A long-lived nuget.org API key in a GitHub secret. Rejected: a secret to
  rotate, and the key is usable from anywhere, not only from this workflow.
- GitHub Packages instead of nuget.org. Rejected for now: consumers need a
  feed configuration and a token, and the id is already free publicly.
- Publish by hand from a maintainer machine. Rejected: no record of which
  commit produced the package, and the release stops being reproducible.
- Apache-2.0 instead of MIT. Rejected: the patent grant buys a test helper
  little, and MIT matches the surrounding .NET tooling.
