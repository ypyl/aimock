# Chat Completions Specification

## Purpose

The chat-completions endpoint mimics OpenAI's API shape. In fake mode it
builds deterministic answers from the request alone, so tests can assert on
them without a live model.

## ADDED Requirements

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
