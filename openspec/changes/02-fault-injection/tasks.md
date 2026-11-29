# Tasks

- [ ] Add the two settings (fault rate, fault kind) to `AimockOptions`.
      Verified by `dotnet build`.
- [ ] Add the fault check to the fake branch: hash fraction against the
  rate, kind selection, and the three fault bodies.
      Verified by the tests below.
- [ ] Add tests whose names carry the scenario titles:
  - A 429 fault carries Retry-After and an OpenAI-shaped body
  - A 500 fault carries a server-error body
  - A malformed fault answers 200 with a body that is not JSON
  - The same request always gets the same fault
  - Zero rate keeps the normal answer
      Verified by `dotnet test` and every scenario title appearing in a test
      name.
- [ ] Update `README.md` (configuration and modes) and `CHANGELOG.md` under
  `## Unreleased`.
      Verified by reading and by `bash scripts/check-change.sh`.
- [ ] Run `bash scripts/verify.sh` and the review-change checklist.
      Verified by exit code 0.
