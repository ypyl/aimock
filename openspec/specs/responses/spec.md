# responses Specification

## Purpose
The responses endpoint mimics OpenAI's Responses API. In fake mode it builds
a deterministic completed answer from the request alone, so clients on the
newer surface can test without a live model.

## Requirements

### Requirement: Fake mode completes responses requests

A fake-mode responses request SHALL get a completed Responses-shaped
answer whose output message text names the last user input, with an id
derived from the request, so identical requests get identical ids.

#### Scenario: A responses request gets a completed response echoing the last user input

- **WHEN** a fake-mode request posts a user input to `/v1/responses`
- **THEN** the response object is a completed response
- **AND** the output message text names the user input

#### Scenario: An identical responses request returns the same id

- **WHEN** the same responses request is posted twice in fake mode
- **THEN** both responses carry the same id

### Requirement: Fake mode returns schema-conforming JSON for responses text formats

When a fake-mode responses request sets its text format to `json_schema`
with a schema, the output message text MUST be a JSON instance conforming
to that schema. A `json_object` text format MUST produce a JSON object.

#### Scenario: A responses request with a json_schema text format returns conforming JSON

- **WHEN** a fake-mode responses request declares a json_schema text
  format with a schema requiring a string property
- **THEN** the output message text parses as JSON and carries the required
  property with a string value

#### Scenario: A responses request with a json_object text format returns a JSON object

- **WHEN** a fake-mode responses request declares a json_object text
  format
- **THEN** the output message text parses as a JSON object

### Requirement: Streaming responses requests are rejected with a clear error

A responses request that sets `stream` to true SHALL get a clear 400 error
naming the fix, not a fake stream.

#### Scenario: A streaming responses request is rejected with a clear error

- **WHEN** a fake-mode responses request sets `stream` to true
- **THEN** the response status is 400 and the body names the fix

### Requirement: Responses requests record and replay like chat requests

Record mode SHALL forward a responses request's raw body upstream, save
the exchange under the request hash, and return the real answer. Replay
mode SHALL return a recorded answer verbatim and answer a miss with the
same loud 404 chat completions uses.

#### Scenario: A responses request is recorded and replayed

- **WHEN** a responses request is recorded against an upstream and the
  same request is then sent in replay mode
- **THEN** the replay response carries the recorded body verbatim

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
