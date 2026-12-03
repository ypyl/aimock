# Design

## The choice: match the tail, not a list of prefixes

Two ways to serve a client whose base URL aimock does not know:

1. **Enumerate prefixes.** `Aimock:BasePaths: ["/openai", "/openai/development"]`,
   each mounted with both operations appended. Predictable, but every gateway
   and every deployment id needs its own entry, and
   `/openai/deployments/{deployment}/chat/completions` cannot be listed at all
   without a route parameter per shape. The tester would be maintaining a list
   of URLs the client already knows.
2. **Match the tail.** One route that accepts any path and dispatches on the
   last segments. Every shape in the request is covered by construction, and a
   new gateway needs no configuration.

The tail wins. What it costs is that aimock answers a path nobody configured to
be an aimock path, which is why the open match has an off switch and why an
unmatched path gets a 404 that names the two paths that do work.

## Routes

`MapAimock` stops mapping `/v1/chat/completions` and `/v1/responses` separately
and maps one `MapPost("/{**path}")`. The handler reads the request path, strips
a trailing slash, and compares case-insensitively:

| Path tail | Operation |
|---|---|
| `chat/completions` | chat completions |
| `responses` | responses |
| anything else | 404 naming both tails |

`/v1/chat/completions` ends in `chat/completions`, so the concrete path is one
case of the same match rather than a second code path. Route precedence never
enters it: there is one route.

`/healthz` and `/v1/models` are GETs and stay exactly where they are. The
catch-all is registered for POST only, so it cannot shadow them.

`Aimock:AcceptAnyBasePath` defaults to `true`. With `false` the handler
answers only the paths whose full text is `/v1/chat/completions` or
`/v1/responses`, which is today's behavior.

## What does not change

The request body decides everything else. The hash that keys recordings and
faults is computed from the body, so the same request posted to two paths
replays from the same recording and trips the same fault. Record mode forwards
to `UpstreamBaseUrl` plus the operation path as before: the caller's path is
not the upstream's path, and guessing that it is would send a gateway prefix to
OpenAI.

## Alternatives rejected

- **Routing middleware that rewrites the path before routing.** It runs for
  every request in the host, including the host's own endpoints, and a test
  host that embeds aimock would have its paths rewritten too.
- **Accepting any path whatever.** A typo or a wrong base URL would be answered
  instead of failing, and a mock that answers everything hides the bug it is
  meant to expose.
- **A prefix allowlist on top of the tail match.** Nothing asked for it, and
  the off switch already covers the one case it would serve.
