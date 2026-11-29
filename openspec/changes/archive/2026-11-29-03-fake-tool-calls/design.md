# Design

## Context

`FakeResponses` has two builders, one per transport, both producing the
content the other features already define (echo, structured output). The
schema-instance walker from the structured-output change is available and
reused here. See proposal.md for motivation.

## Goals / Non-Goals

**Goals:**

- An agent loop can run against fake mode: it declares tools, receives one
  tool call with schema-conforming arguments, sends the tool result, and
  receives a plain answer.
- Deterministic: the tool call id comes from the request hash.

**Non-Goals:**

- Choosing which tool to call beyond "the first declared one". Scripted
  tool selection would need fixture-style configuration, which is what
  record mode is for.
- Parallel tool calls, namespaced tools, custom tools. OpenAI Chat's plain
  function tool shape covers the clients in scope.
- Tool-call chunk splitting. The whole call rides one event; clients that
  concatenate argument deltas reassemble it correctly.

## Decisions

**First declared tool, minimal arguments.** The first `function` entry in
`tools` is the called tool, and its arguments are the minimal instance of
its `parameters` schema built by the existing schema walker. Deterministic,
schema-conforming, and no new machinery. A tool without a `parameters`
object gets `{}`.

**Tool result ends the loop.** When the last message role is `tool`, the
answer is the plain echo with finish reason `stop`. Without this rule an
agent loop would spin: the follow-up request still carries tools, so the
fake would call the tool again.

**Precedence: tools, then structured output, then echo.** A request that
carries both `tools` and `response_format` is asking for a tool call in
practice; the loop needs it, and the structured output request can be sent
without tools. The precedence is recorded here for the next change that
touches it.

## Risks / Trade-offs

- [A request with several tools always calls the first] → Documented in the
  README; the alternative is configuration, which record mode already
  provides.
