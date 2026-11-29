# Design

The decision and its alternatives are in
`adr/0002-embeddable-nuget-library.md`. This document is the change-local
approach.

## Context

`Program.cs` holds the endpoint mapping, mode validation, fault selection,
replay lookup, and the upstream forwarder as top-level locals. The tests
build the host through `WebApplicationFactory<Program>` and configure
settings through the host builder.

## Goals / Non-Goals

**Goals:**

- The library packs with `dotnet pack` and mounts with two lines.
- The standalone host keeps its behavior, its configuration section, and
  its test suite untouched in outcome.
- The public surface stays two extension methods and the options class.

**Non-Goals:**

- Publishing to any feed. CI produces the artifact; the human decides.
- Middleware, route grouping, or path-prefix options. Consumers mount at
  the root; a prefix option can come when a consumer needs one.
- Source-link, symbol packages, and NuGet metadata polish. The package is
  an artifact until the human publishes; polish rides with that decision.

## Decisions

**Library layout.** Everything moves except `Program.Main`: the endpoint
locals become internal static classes in the library, and one public
static class `AimockExtensions` exposes `AddAimock(this IServiceCollection,
Action<AimockOptions>?)` and `MapAimock(this IEndpointRouteBuilder)`.
`AddAimock` registers the recordings store, the upstream named client,
and binds the options from the `Aimock` configuration section with the
optional delegate applied last. `MapAimock` maps the four endpoints and
throws on an unknown mode, the same throw the executable performs today.

**Host layout.** `src/Aimock.Host` is a minimal-API executable whose
`Program` calls `AddAimock`, builds, calls `MapAimock`, and runs. It keeps
the `public partial class Program` marker the tests need. The test project
switches its project reference to the host; every existing test keeps its
meaning.

**Embedding proof.** A new test class builds its own tiny host with
`WebApplicationFactory` from a test-local `Program` that calls the two
extensions with fake mode, and posts one chat request and one responses
request. This is the contract the package sells, proved the way a consumer
uses it.

**Pack versioning.** The csproj carries no version. `dotnet pack -p:Version=
<semver>` sets it from the release tag, per the repository rule that
versions live in tags; CI packs with a dev suffix so artifacts are
distinguishable but not shippable by accident.

## Risks / Trade-offs

- [Two projects add solution ceremony for a one-binary tool] → The split
  buys in-process mounting, the main feature; the host stays under 20
  lines.
- [The extension signatures become a contract once published] → Kept to
  two methods and the options; the ADR names publication as the point of
  no return, and it is deferred.
