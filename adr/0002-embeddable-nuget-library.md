# 0002. An embeddable library plus a thin host, packaged as Aimock

- Status: Accepted
- Date: 2026-11-29

## Context

aimock is one minimal-API executable. A test suite that wants it must run
the process and point its OpenAI client at a port, which costs a process, a
port, and startup time in every test run. The endpoints are already minimal
API mappings plus two registered services, so the same code can be mounted
inside any ASP.NET Core host. The `Aimock` package id is unclaimed on
nuget.org as of 2026-11-29 (search: 0 hits; flat container: no versions),
though the npm registry carries CopilotKit's unrelated `@copilotkit/aimock`.

## Decision

We will split the repository into a class library and a thin host. The
library, `src/Aimock`, carries everything except `Program.Main`: the
options, the response builders, the schema walker, the recordings store,
the fault and forwarding logic, and two public extensions:
`AddAimock`, which registers the services and binds the options, and
`MapAimock`, which maps the chat-completions, responses, models, and health
endpoints. The host, `src/Aimock.Host`, is an executable that calls those
two lines and keeps today's standalone behavior unchanged.

The library packs with `dotnet pack` as `Aimock`. CI packs it on every run
and publishes the package as an artifact. The package version comes from
the release tag at pack time, per the repository's no-version-file rule; CI
artifacts carry a dev suffix. Publishing to any feed, public or private,
is deliberately out of scope: a published package is a contract that
cannot be retracted, and the human owns that decision.

The public contract is small: `AimockOptions`, `AddAimock`, `MapAimock`,
and the shapes those produce. Everything else stays internal.

## Consequences

- Two projects where there was one; the solution gains the host.
- `WebApplicationFactory` tests keep running against the host's `Program`,
  so the existing suite proves the split changed nothing.
- A consumer's test host can mount aimock in-process with two lines and
  no port.
- The extension method signatures become a compatibility contract once
  the package is published; before that, only this repository consumes
  them.
- The local run command moves from `src/Aimock` to `src/Aimock.Host`.
- No new dependency, service, store, or trust boundary: the same code,
  redistributed, so no threat model was run for this change.

## Alternatives

- Keep one executable only. Rejected: in-process testing, the main
  benefit, is impossible without a library.
- Ship the source and let consumers copy it. Rejected: no versioning, no
  fix flow, drift per consumer.
- Publish to nuget.org in the same change. Deferred: publishing is
  irreversible and the human owns it; the package artifact is ready for
  that decision whenever it comes.
