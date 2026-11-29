# Tasks

- [x] Write `adr/0002-embeddable-nuget-library.md` and index both ADRs in
  `adr/README.md` (0001 was missing from the index).
      Verified by reading the index and `bash scripts/check-change.sh`.
- [x] Turn `src/Aimock` into the library: move the endpoint logic out of
  `Program.cs` into internal classes; add the public `AddAimock` and
  `MapAimock` extensions; pack properties on the csproj.
      Verified by `dotnet build` and `dotnet pack`.
- [x] Add `src/Aimock.Host` calling the two extensions; add it to the
  solution; the test project references the host.
      Verified by `dotnet test` with all existing tests passing.
- [x] Add the embedding test class: an in-process host built from the
  library serves chat completions and responses.
      Verified by `dotnet test` and both scenario titles appearing in test
      names.
- [x] CI gains the pack step and attaches the package as an artifact.
      Verified by a green branch run whose artifacts list the package.
- [x] Update `AGENTS.md` Project facts (Run line), `README.md`, and
  `CHANGELOG.md`.
      Verified by reading and by `bash scripts/check-change.sh`.
- [x] Run `bash scripts/verify.sh` and the review-change checklist.
      Verified by exit code 0.
