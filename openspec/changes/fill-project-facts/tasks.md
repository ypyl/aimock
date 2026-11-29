# Tasks

- [x] Set `x-level: L0` and `skip_specs: true` in `.openspec.yaml`.
      Verified by `bash scripts/check-change.sh`.
- [x] Fill **What this is** and every Project facts line in `AGENTS.md` with the
      human's 2026-11-29 answers, recording template origin as unknown.
      Verified by reading the section: no placeholder text remains.
- [x] Confirm the declared commands run: `dotnet format --verify-no-changes`,
      `dotnet build`, `dotnet test`.
      Verified by exit code 0 for each, confirmed 2026-11-29.
- [x] Run `bash scripts/verify.sh`.
      Verified by exit code 0.
