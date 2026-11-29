# Chat Completions Delta

## ADDED Requirements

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
