# Conventions

How the code is written here. One rule per heading, two lines each, and a rule
with no trigger is ignored. The ownership rule and how to add one are in
`AGENTS.md` under **Files**.

## Formatting and naming

Follow standard .NET conventions: file-scoped namespaces, implicit usings,
nullable reference types on. When in doubt, match the file you are editing.

## Error handling and logging

Endpoint failures return an OpenAI-shaped `{"error":{...}}` body with a
meaningful HTTP status, so mock-oriented clients fail the way they would
against the real API.

## Testing

`dotnet test` must pass before a change merges. Network calls never happen in
the test suite: record mode is exercised against an in-process stub handler.

## Dependencies

None yet.

## Repository

Ignore build output by a path anchored at the repository root: `/dist/`, never
`dist/`. An unanchored pattern also matches a directory of that name deeper in
the tree, so a build can drop files a page loads and still succeed on the machine
that already has them.
