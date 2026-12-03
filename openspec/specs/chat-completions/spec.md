# chat-completions Specification

## Purpose
The chat-completions endpoint mimics OpenAI's API shape. In fake mode it
builds deterministic answers from the request alone, so tests can assert on
them without a live model.

## Requirements

### Requirement: Fake mode echoes the last user message

When a chat-completions request carries no JSON output format, the fake
response's assistant message SHALL name the last user message.

#### Scenario: A request without response_format repeats the last user message

- **WHEN** a chat-completions request with no `response_format` is posted in
  fake mode
- **THEN** the assistant message content names the last user message

### Requirement: Fake mode answers are deterministic

The fake response id SHALL be derived from the request, so the same request
always produces the same id.

#### Scenario: An identical request returns the same response id

- **WHEN** the same chat-completions request is posted twice in fake mode
- **THEN** both responses carry the same id

### Requirement: Fake mode returns schema-conforming JSON for json_schema requests

When a chat-completions request sets `response_format` to `type:
"json_schema"` with a schema, the fake response's assistant message content
MUST be a JSON string that conforms to that schema: every required property
present with a value of the declared type, object properties filled
recursively, arrays carrying one conforming item, and enum properties
carrying one of the declared values.

#### Scenario: A strict json_schema request returns conforming JSON content

- **WHEN** a fake-mode request declares a schema with required properties of
  types string, integer, and boolean
- **THEN** the assistant message content parses as JSON and carries every
  required property with a value of the declared type

#### Scenario: Nested objects and arrays in the schema are filled

- **WHEN** a fake-mode request declares a required array of objects whose
  properties are all required
- **THEN** the assistant message content carries one array item, and that
  item carries every required nested property

#### Scenario: An enum property gets a value from the enum

- **WHEN** a fake-mode request declares a required property with an enum
- **THEN** the assistant message content carries one of the enum's values

### Requirement: Fake mode returns a JSON object for json_object requests

When a chat-completions request sets `response_format` to `type:
"json_object"`, the fake response's assistant message content MUST be a JSON
object string.

#### Scenario: A json_object request returns a JSON object

- **WHEN** a fake-mode request sets `response_format` to `type: "json_object"`
- **THEN** the assistant message content parses as a JSON object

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

### Requirement: Fake mode injects faults at a configured rate

Fake mode SHALL answer a chat-completions request with a fault instead of a
completion when the configured fault rate is above zero and the request's
rate check trips. With no rate configured, or a rate of zero, every request
gets a normal answer.

#### Scenario: A 429 fault carries Retry-After and an OpenAI-shaped body

- **WHEN** the fault kind is `429` and a request trips the rate
- **THEN** the response status is 429 with a `Retry-After` header
- **AND** the body is an OpenAI-shaped rate-limit error

#### Scenario: A 500 fault carries a server-error body

- **WHEN** the fault kind is `500` and a request trips the rate
- **THEN** the response status is 500 with an OpenAI-shaped server-error
  body

#### Scenario: A malformed fault answers 200 with a body that is not JSON

- **WHEN** the fault kind is `malformed` and a request trips the rate
- **THEN** the response status is 200
- **AND** the body does not parse as JSON

#### Scenario: The same request always gets the same fault

- **WHEN** the same request trips the rate twice
- **THEN** both responses carry the same status and body

#### Scenario: Zero rate keeps the normal answer

- **WHEN** no fault rate is configured and a request arrives
- **THEN** the response is a normal fake completion

### Requirement: Fake mode answers tool requests with a tool call

When a chat-completions request in fake mode declares tools and the
conversation does not end with a tool result, the assistant message SHALL
carry one tool call for the first declared tool, with arguments that
conform to that tool's parameters schema, and the finish reason SHALL be
`tool_calls`.

#### Scenario: A request with tools gets a tool call for the first tool with schema-conforming arguments

- **WHEN** a fake-mode request declares one tool with a parameters schema
  requiring a string property
- **THEN** the assistant message carries one tool call naming that tool
- **AND** the tool call's arguments parse as JSON and carry the required
  property with a string value
- **AND** the finish reason is `tool_calls`

#### Scenario: A streaming request with tools carries the tool call in one event

- **WHEN** the same tool request is sent with `stream` true
- **THEN** one chunk event carries the whole tool call
- **AND** the following event carries the `tool_calls` finish reason before
  the `[DONE]` sentinel

### Requirement: Fake mode answers the turn after a tool result with plain content

When the last message of a fake-mode conversation is a tool result, the
answer SHALL be a plain assistant message with the stop finish reason and
no tool calls.

#### Scenario: The turn after a tool result gets a plain answer

- **WHEN** a fake-mode conversation ends with a tool result message
- **THEN** the assistant message carries plain content and no tool calls
- **AND** the finish reason is `stop`

### Requirement: Chat completions answer at the client's path

A chat-completions request SHALL be answered at any request path whose last
two segments are `chat/completions`, whatever precedes them and whatever
query string follows, so a client that builds its URL from a gateway prefix
or a deployment segment reaches aimock without a path mapping. The answer
SHALL NOT depend on the path.

#### Scenario: A chat completion under a gateway prefix is answered

- **WHEN** the same chat-completions request is posted to
  `/v1/chat/completions` and to `/openai/development/v1/chat/completions` in
  fake mode
- **THEN** both answers carry the same id and the same assistant content

#### Scenario: A chat completion behind a deployment segment is answered

- **WHEN** a fake-mode chat-completions request is posted to
  `/openai/deployments/my-deployment/chat/completions?api-version=2024-10-21`
- **THEN** the answer is the same fake completion `/v1/chat/completions`
  gives for that request

#### Scenario: A chat request whose path is not a chat completion is not answered

- **WHEN** a request is posted to `/openai/v1/completions`
- **THEN** the response status is 404
- **AND** the body names the paths aimock does serve

### Requirement: The accepted base paths are configurable

The open match SHALL be the default. A configured base-path setting SHALL
narrow it to the exact `/v1/chat/completions` path, so a project can make an
unexpected path fail loudly instead of being answered.

#### Scenario: The open match can be turned off

- **WHEN** aimock runs with the base-path setting turned off
- **AND** a chat-completions request is posted to `/openai/v1/chat/completions`
- **THEN** the response status is 404
- **AND** the same request posted to `/v1/chat/completions` is still answered
