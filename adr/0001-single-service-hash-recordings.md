# 0001. A single minimal-API service with hash-keyed file recordings

- Status: Accepted
- Date: 2026-11-29

## Context

aimock exists so tests of OpenAI-style clients run without a live model: the
same tool must fake answers, record real traffic once, and replay it forever
after. The store must be inspectable and diffable, because a human approves
recordings as fixtures.

## Decision

We will build one ASP.NET Core minimal-API project (`src/Aimock`, .NET 10) with
three endpoints (`/v1/chat/completions`, `/v1/models`, `/healthz`), a mode
switch in configuration, and one JSON file per recording under `recordings/`,
keyed by the SHA-256 of the raw request body. Record mode forwards the raw body
upstream and saves the raw response; replay looks the hash up; fake builds a
deterministic OpenAI-shaped response in memory.

## Consequences

Replay matching is exact-byte: any change to the request body misses. Streaming
requests are rejected rather than faked. Recordings stay human-readable in git;
private traffic stays out by default (`recordings/` is ignored).

## Alternatives

- SQLite or a single JSON bundle: less diffable, no gain at this size.
- Header- or semantic matching for replay: useful later, more machinery now.
- SSE streaming support: real chunk shapes differ per provider; deferred until
  a test actually needs it.
