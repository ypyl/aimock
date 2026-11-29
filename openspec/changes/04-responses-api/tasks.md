# Tasks

- [x] Build the responses completion in `FakeResponses`: completed
  Responses shape, output text from the user input or the text format,
  deterministic id.
      Verified by `dotnet test`.
- [x] Add the `/v1/responses` endpoint: fake, record (shared forwarder with
  the upstream path), replay (shared miss error), and a clear 400 for
  `stream: true`.
      Verified by the tests below.
- [x] Add tests whose names carry the scenario titles:
  - A responses request gets a completed response echoing the last user input
  - An identical responses request returns the same id
  - A responses request with a json_schema text format returns conforming JSON
  - A responses request with a json_object text format returns a JSON object
  - A streaming responses request is rejected with a clear error
  - A responses request is recorded and replayed
      Verified by `dotnet test` and every scenario title appearing in a test
      name.
- [x] Update `README.md` (endpoints, modes) and `CHANGELOG.md` under
  `## Unreleased`.
      Verified by reading and by `bash scripts/check-change.sh`.
- [x] Run `bash scripts/verify.sh` and the review-change checklist.
      Verified by exit code 0.
