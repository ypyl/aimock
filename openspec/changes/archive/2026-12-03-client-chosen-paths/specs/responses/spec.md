# Responses Specification

## Purpose

The responses endpoint mimics OpenAI's Responses API. In fake mode it builds
a deterministic completed answer from the request alone, so clients on the
newer surface can test without a live model.

## ADDED Requirements

### Requirement: Responses answer at the client's path

A responses request SHALL be answered at any request path whose last segment
is `responses`, whatever precedes it and whatever query string follows, so a
client that builds its URL from a gateway prefix or a deployment segment
reaches aimock without a path mapping. The answer SHALL NOT depend on the
path.

#### Scenario: A responses request under a gateway prefix is answered

- **WHEN** the same responses request is posted to `/v1/responses` and to
  `/openai/va/responses` in fake mode
- **THEN** both answers carry the same id and the same output text

#### Scenario: A responses request behind a deployment segment is answered

- **WHEN** a fake-mode responses request is posted to
  `/openai/deployments/my-deployment/responses?api-version=2024-10-21`
- **THEN** the answer is the same completed response `/v1/responses` gives
  for that request
