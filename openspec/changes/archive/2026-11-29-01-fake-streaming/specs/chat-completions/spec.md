# Chat Completions Delta

## ADDED Requirements

### Requirement: Fake mode streams chunked events for streaming requests

When a chat-completions request in fake mode sets `stream` to true, the
service SHALL answer with `text/event-stream` carrying OpenAI chunk events:
a role event, the content split into events, a finish event, and the
`[DONE]` sentinel. The id and the reassembled content SHALL match the
non-streaming answer for the same request.

#### Scenario: A stream request returns chunk events ending in the DONE sentinel

- **WHEN** a fake-mode chat-completions request sets `stream` to true
- **THEN** the response content type is `text/event-stream`
- **AND** every event before the sentinel is a `chat.completion.chunk`
- **AND** the first event's delta names the assistant role
- **AND** the last event before the sentinel carries the stop finish reason
- **AND** the stream ends with a `[DONE]` sentinel
- **AND** reassembling the delta content equals the non-streaming answer's
  content for the same request

#### Scenario: The streaming id matches the non-streaming id

- **WHEN** the same request body is sent twice in fake mode, once with
  `stream` true and once with `stream` false
- **THEN** both responses carry the same id

#### Scenario: include_usage adds a usage event before the sentinel

- **WHEN** a fake-mode streaming request sets
  `stream_options.include_usage` to true
- **THEN** an event with empty choices and a usage object arrives after the
  finish event and before the `[DONE]` sentinel

### Requirement: Record and replay no longer reject streaming requests

A streaming chat-completions request SHALL NOT be rejected for being a
streaming request. In record mode the raw upstream response is saved and
returned as received, without pacing; in replay mode a recorded stream is
returned verbatim.

#### Scenario: A recorded stream replays verbatim

- **WHEN** a streaming request is recorded in record mode and the same
  request is then sent in replay mode
- **THEN** the replay response carries the recorded body and content type
