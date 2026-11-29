# Design

## Context

`FakeResponses.ChatCompletion` builds one JSON body from the parsed request.
`Program.cs` rejects `stream: true` with a 400 before dispatching on mode.
The non-streaming content already handles the echo and structured output;
streaming must carry exactly that content, split into events. See
proposal.md for motivation.

## Goals / Non-Goals

**Goals:**

- The event stream parses with any OpenAI SSE client: correct chunk shape,
  sentinel, and optional usage event.
- The reassembled content is identical to the non-streaming answer, so tests
  written against one transfer between tests.
- Deterministic: the same request yields the same events, the same chunk
  split, the same id.

**Non-Goals:**

- Timing: no time-to-first-byte, no per-event delay, no pacing. Events are
  written and flushed as fast as the server can write them; the client
  still receives them incrementally because each event is flushed.
- Streaming tool calls (child 03 lands tool calls; its streaming shape is
  one tool-call event, no argument-splitting).
- Compression, keep-alive framing beyond the event format.

## Decisions

**Chunk split: one event per word.** The content is split on spaces; every
word becomes one delta event with its trailing space. Deterministic, easy to
assert, and the split is stable for the same content. Alternative rejected:
fixed 8-character slices, which split words arbitrarily and make tests noisy.

**Events are prebuilt as one string, written with flushes per event.**
`FakeResponses.ChatCompletionStream` returns the full SSE payload as a
string; the endpoint writes it with `Results.Stream` over a reader that
yields per event so a client can still observe incremental arrival. No
timers, no background tasks.

**The 400 moves, not just disappears.** `Program.cs` stops rejecting
`stream` before dispatch; fake branches on it, record proxies it raw, replay
looks it up. Nothing special-cases streaming in record or replay: the raw
body is bytes like any other.

**Usage event shape.** OpenAI's streaming usage event carries an empty
`choices` array and the `usage` object; it arrives after the finish event.
The non-streaming answer already reports zero tokens; the usage event
reports the same zeros.

## Risks / Trade-offs

- [A client that expects pacing sees the whole stream at once] → The
  content and framing are correct; timing simulation is explicitly out of
  scope. Marked in the README.
- [Record mode collapses pacing of a real stream] → The bytes are saved and
  returned identically; only the arrival timing differs. The README says
  record does not preserve pacing.
