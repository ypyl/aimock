# Chat Completions Specification

## Purpose

The chat-completions endpoint mimics OpenAI's API shape. In fake mode it
builds deterministic answers from the request alone, so tests can assert on
them without a live model.

## ADDED Requirements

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
