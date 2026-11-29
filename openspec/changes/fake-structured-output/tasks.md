# Tasks

- [x] Implement the schema walker in a new `SchemaInstances` source file:
  fixed values per type, required properties only, enum/const, one array
  item, `$ref` cycle guard, combinator fallback with a `shortcut:` marker.
  Verified by `dotnet build`.
- [x] Wire `response_format` into `FakeResponses.ChatCompletion`: `json_schema`
  and `json_object` produce JSON content, everything else keeps the echo.
  Verified by the tests below.
- [x] Add tests whose names carry the scenario titles:
  - A request without response_format repeats the last user message
  - An identical request returns the same response id
  - A strict json_schema request returns conforming JSON content
  - Nested objects and arrays in the schema are filled
  - An enum property gets a value from the enum
  - A json_object request returns a JSON object
  Verified by `dotnet test` and by every scenario title appearing in a test
  name.
- [x] Update `README.md` fake-mode description for structured output answers.
  Verified by reading the Modes section.
- [x] Add the `CHANGELOG.md` entry under `## Unreleased`.
  Verified by `bash scripts/check-change.sh`.
- [x] Run `bash scripts/verify.sh` and the review-change checklist before
  committing.
  Verified by exit code 0 and the review notes in the archive commit.
