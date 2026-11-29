# Chat Completions Delta

## ADDED Requirements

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
