# Tasks

- [x] Add `AcceptAnyBasePath` (default `true`) to the options and to
  `src/Aimock.Host/appsettings.json`.
  Verified by `dotnet build`.
- [x] Replace the two `MapPost` registrations in `MapAimock` with one
  `MapPost("/{**path}")` that dispatches on the path tail: `chat/completions`
  to the chat handler, `responses` to the responses handler, anything else a
  404 whose body names both tails. The exact `/v1/...` paths keep working with
  the setting off, and keep returning 404 with it on when the tail does not
  match.
  Verified by `dotnet build` and the tests below.
- [x] Add tests whose names carry the scenario titles:
  - A chat completion under a gateway prefix is answered
  - A chat completion behind a deployment segment is answered
  - A chat request whose path is not a chat completion is not answered
  - The open match can be turned off
  - A responses request under a gateway prefix is answered
  - A responses request behind a deployment segment is answered
  Verified by `dotnet test` and by every scenario title appearing in a test
  name.
- [x] Update the `README.md` endpoints section: the operations answer at any
  path that ends in `chat/completions` or `responses`, the setting that narrows
  it, and the two paths that are still exact.
  Verified by reading the section.
- [x] Add the `CHANGELOG.md` entry under `## Unreleased`.
  Verified by `bash scripts/check-change.sh`.
- [x] Run `bash scripts/verify.sh` and the review-change checklist before
  committing.
  Verified by exit code 0 and the review notes in the archive commit.
