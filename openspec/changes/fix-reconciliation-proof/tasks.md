# Tasks

- [x] Upload the pushed `.nupkg` as a run artifact in `publish.yml`, so the
  uploaded bytes exist for a later comparison.
      Verified by parsing the workflow: the job runs 10 steps and
      "Keep the uploaded package" is the last one. The next publish run
      confirms it attaches the file.
- [x] Record the signing fact in `REPO-FACTS.md` with its evidence.
      Verified by `bash scripts/check-change.sh`.
- [x] Write `docs/release.md` with the release procedure and the corrected
  reconciliation, and link it from `README.md`.
      Verified against the published 0.1.0: link 2 matches exactly (the
      tag `aimock-v0.1.0` is commit `0f8bdfe`, and the published nuspec
      carries the same commit), and `LICENSE` in the published package is
      byte-identical to the repository's. Link 1's entry diff needs the run
      artifact, which the 0.1.0 run did not upload; the next release
      exercises it in full.
- [x] Run `bash scripts/verify.sh`.
      Verified by exit code 0.
