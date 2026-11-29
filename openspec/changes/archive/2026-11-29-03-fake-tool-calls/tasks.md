# Tasks

- [x] Add the tool-call branch to both builders: the first declared
  function tool, minimal schema-conforming arguments via the existing
  walker, `tool_calls` finish reason, deterministic call id.
      Verified by `dotnet test`.
- [x] End the loop on a tool result: a conversation whose last message is a
  tool result gets the plain answer with `stop`.
      Verified by the tests below.
- [x] Add tests whose names carry the scenario titles:
  - A request with tools gets a tool call for the first tool with schema-conforming arguments
  - A streaming request with tools carries the tool call in one event
  - The turn after a tool result gets a plain answer
      Verified by `dotnet test` and every scenario title appearing in a test
      name.
- [x] Update `README.md` (fake-mode row) and `CHANGELOG.md` under
  `## Unreleased`.
      Verified by reading and by `bash scripts/check-change.sh`.
- [x] Run `bash scripts/verify.sh` and the review-change checklist.
      Verified by exit code 0.
