# Embedding Delta

## ADDED Requirements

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
