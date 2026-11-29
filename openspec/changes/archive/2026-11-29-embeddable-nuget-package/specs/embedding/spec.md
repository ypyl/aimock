# Embedding Specification

## Purpose

A host application can mount aimock's endpoints in-process from the Aimock
package, so a test host gets the same mock behavior with no second process
and no port.

## ADDED Requirements

### Requirement: A host that adds aimock serves the mock endpoints

A host that registers aimock's services and maps its endpoints SHALL serve
the chat-completions, responses, models, and health endpoints with the
same behavior as the standalone service.

#### Scenario: A host that adds aimock serves chat completions

- **WHEN** a host registers aimock's services in fake mode and maps its
  endpoints
- **AND** a chat-completions request is posted to the host in-process
- **THEN** the answer is the same fake completion the standalone service
  gives

#### Scenario: A host that adds aimock serves responses

- **WHEN** the same host receives a responses request
- **THEN** the answer is the same completed fake response the standalone
  service gives
