# embedding Specification

## Purpose
A host application can mount aimock's endpoints in-process from the Aimock
package, so a test host gets the same mock behavior with no second process
and no port.

## Requirements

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

### Requirement: The package declares the release version

When the library is packed for a version, the package SHALL declare exactly
that version, so a release's identity comes from the release and never from
a file that drifts.

#### Scenario: Packing for a version declares that version

- **WHEN** the library is packed with the version 9.9.9
- **THEN** the package's metadata declares version 9.9.9

### Requirement: The package carries its license and readme

Every packed package SHALL declare its license and carry a readme, so a
consumer can tell what they install and under what terms.

#### Scenario: A packed package declares its license and carries a readme

- **WHEN** the library is packed
- **THEN** the package's metadata declares an MIT license
- **AND** the package carries a readme entry
