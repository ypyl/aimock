# Embed aimock in a host app as a NuGet package (L2)

## Why

aimock runs as a process: a test suite must start it, point its client at
a port, and stop it. A test project that references aimock as a package
could mount the endpoints in its own in-process host with two lines and
no port, which is faster and simpler for every ASP.NET Core consumer.

## What Changes

- `src/Aimock` becomes a class library packaged as `Aimock`: the options,
  builders, recordings store, fault and forwarding logic, and two public
  extensions, `AddAimock` and `MapAimock`.
- `src/Aimock.Host` becomes the thin executable that calls them; the
  standalone service keeps today's behavior and configuration.
- CI packs the library and attaches the package as an artifact. The
  package version comes from the release tag; CI artifacts carry a dev
  suffix. Publishing to any feed stays out of scope and remains the
  human's decision.
- The ADR index in `adr/README.md` gains its missing 0001 row and the new
  0002 row, so the contract document is truthful.

## Routing

0. **Observable behavior:** a host that references the package can serve
   aimock's endpoints in-process. The standalone service's behavior is
   unchanged.
1. **Undoable:** one commit reverts the split; no data moves.
2. **Machine-provable:** a minimal in-process host built in the test
   project serves chat and responses requests; the existing 29-test suite
   keeps passing against the host, proving the standalone path.
3. **Outside dependencies:** the package's public surface
   (`AimockOptions`, `AddAimock`, `MapAimock`) is a new contract, named in
   `adr/0002-embeddable-nuget-library.md`. Nothing existing depends on it
   yet.

Level: L2, a packaging decision that creates a public contract. The ADR
is the first gate.

## Capabilities

**New Capabilities:**
- `embedding`: mounting aimock's endpoints inside another host from the
  package.

**Modified Capabilities:** none; the durable `chat-completions` and
`responses` specs describe endpoint behavior that does not move.

## Impact

- `src/Aimock` (library csproj, the moved code, the two extensions),
  `src/Aimock.Host` (new executable), `Aimock.slnx`, tests reference the
  host and gain an embedding test class.
- `.github/workflows/ci.yml` gains the pack step.
- `AGENTS.md` Project facts: the Run line moves to `src/Aimock.Host`.
- `README.md`, `CHANGELOG.md`, `adr/README.md`.

## Approval

- Gate: L2 ADR
- Approved by: Yauhen Pyl
- Approved at: 2026-11-29
- Artifact: adr/0002-embeddable-nuget-library.md sha256:2c867900c369ca0d6cc09891654873a7cc6efe91ae8c529c796a4c2a2e895735
- Artifact: openspec/changes/embeddable-nuget-package/proposal.md sha256:efd3effd6a60d74eac24225f53a7b37f16815688e6163e5de2e8171968c8d9af
- Words: "(none)"
- Gate: L2 delta spec
- Approved by: Yauhen Pyl
- Approved at: 2026-11-29
- Artifact: openspec/changes/embeddable-nuget-package/specs/embedding/spec.md sha256:ebafc9e5227508f806cee6c09c2627c4692780d2db71f60801623d06dd05bdc1
- Artifact: openspec/changes/embeddable-nuget-package/proposal.md sha256:efd3effd6a60d74eac24225f53a7b37f16815688e6163e5de2e8171968c8d9af
- Words: "(none)"

