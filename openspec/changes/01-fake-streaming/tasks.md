# Tasks

- [x] Build the SSE payload in `FakeResponses`: role event, one content
  event per word, finish event, optional usage event, `[DONE]` sentinel, id
  shared with the non-streaming answer.
      Verified by `dotnet test`.
- [x] Wire the endpoint: fake mode branches on `stream`; the blanket 400 for
  streaming is removed; record and replay handle streams like any request.
      Verified by the tests below.
- [x] Add tests whose names carry the scenario titles:
  - A stream request returns chunk events ending in the DONE sentinel
  - The streaming id matches the non-streaming id
  - include_usage adds a usage event before the sentinel
  - A recorded stream replays verbatim
      Verified by `dotnet test` and every scenario title appearing in a test
      name.
- [x] Update `README.md` (modes table, streaming sentence) and
  `CHANGELOG.md` under `## Unreleased`.
      Verified by reading and by `bash scripts/check-change.sh`.
- [x] Run `bash scripts/verify.sh` and the review-change checklist.
      Verified by exit code 0.
