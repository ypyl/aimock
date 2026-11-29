# Design

## Context

Fake mode builds healthy answers from the request alone. The request hash
already drives the response id (child 01 canonicalized it without transport
flags). See proposal.md for motivation.

## Goals / Non-Goals

**Goals:**

- Retry, backoff, and error paths of OpenAI clients are testable in fake
  mode.
- Deterministic: the same request trips the same fault with the same body,
  so tests pin behavior exactly.
- Off by default; the default configuration answers as before.

**Non-Goals:**

- Randomness and seeding. The hash decides, so no seed is needed.
- Latency injection, mid-stream disconnects, and rate-limit headers on
  healthy answers. Those are timing features; the goal covers error
  answers, and streaming faults can come later if a test needs them.
- Faults in record or replay: record proxies the real upstream, replay
  returns recorded bytes; neither invents traffic.

## Decisions

**Rate check from the hash fraction.** The full request-hash hex string is
parsed as a fraction: `long.Parse(hash[..8], hex) / 0x1_0000_0000L`. A
request trips when its fraction is below the configured rate. Deterministic
per request, uniform across requests, and no new hashing: the endpoint
already computes the hash. Alternative rejected: a counter (`every Nth
request`), which depends on server state and breaks parallel tests.

**Cycle position from the next byte.** With kind `cycle`, hash byte 8
(position 8 of the hex string) modulo 3 picks 429, 500, or malformed. The
tests use fixed kinds, so the cycle is covered by construction rather than
by hunting for a hash that lands on each position.

**Faults are results, not exceptions.** The endpoint returns a typed 429,
500, or malformed result from the same branch that returns completions, so
no behavior of the other modes moves. The 429 sets `Retry-After: 1` because
OpenAI sends that header on rate limits and clients parse it for backoff.

## Risks / Trade-offs

- [A test wants a specific request to fault and its fraction does not trip]
  → The tests set rate 1.0 when they want a fault; real suites do the same
  for the requests they care about. The README says how the rate check
  works.
