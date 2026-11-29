# Changelog

One entry per user-facing change, newest first, under `## Unreleased`. The rules
are in `AGENTS.md` under **Versions and changelog**.

## Unreleased

- Fake mode streams. A `stream: true` chat-completions request now gets
  OpenAI chunk events (role, one event per word of the same content a
  non-streaming request would get, finish, `[DONE]`), and
  `stream_options.include_usage` adds the usage event. The streaming and
  non-streaming forms of one conversation share the same response id, which
  is now derived from the request without its transport flags. Record proxies
  streams like any other request and replay returns them verbatim; the old
  400 for streaming is gone.
- Fake mode answers structured output requests. A `response_format` with
  `type: "json_schema"` now gets back assistant content that parses as JSON
  and conforms to the request's schema: every required property present with
  a fixed value of the declared type, nested objects filled, one item per
  array, enum properties carrying a declared value. `type: "json_object"`
  gets a JSON object. Strict structured-output clients work in fake mode
  without a recorded fixture.
- aimock stands up: one .NET 10 minimal-API service mimicking OpenAI's
  `/v1/chat/completions` and `/v1/models`, with three modes — `fake`
  (deterministic in-memory answers), `record` (proxy a real upstream and save
  each exchange to `recordings/`), and `replay` (answer from recordings, no
  network, loud 404 on a miss). Streaming requests are rejected with a clear
  error. 8 tests cover the surface.
