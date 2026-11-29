# Tasks

- [x] Write `adr/0003-publish-to-nuget.md`, index it in `adr/README.md`,
  and write `threat-model.md` for the new trust boundary.
      Verified by reading and `bash scripts/check-change.sh`.
- [x] Add `LICENSE` (MIT) and pack metadata: license expression, README as
  the package readme.
      Verified by `dotnet pack` and inspecting the `.nupkg` contents:
      7 entries including `LICENSE` and `README.md`, nuspec carrying the
      MIT expression and the repository commit.
- [x] Add `.github/workflows/publish.yml`: tag or hand trigger, `nuget`
  environment, `id-token: write`, verify, login, pack from the tag
  version, push with `--skip-duplicate`.
      Verified by review, by the green branch run of `ci.yml`, and by the
      rehearsal of the steps it wraps (verify, pack, push).
- [x] Write `ARCHITECTURE.md`: C4 context and container views with
  nuget.org as an external system and the trusted-publishing boundary.
      Verified by the architecture-doc checklist: every container has a
      path, every external system a client or config path, and the Mermaid
      blocks are `flowchart`.
- [x] Fill the Deploy block in `AGENTS.md` (Release, Deploy, Smoke,
  Rollback) and add `scripts/smoke.sh`.
      Verified by `bash scripts/check-change.sh`; Release was exercised as
      tag-create-and-drop and Smoke ran green against a local feed. The
      Deploy line watches `publish.yml`, which cannot run until this change
      is on trunk, so it is exercised by the first release task below.
- [x] Rehearse in `rehearsal.md`: pack the release version, push to a local
  feed, install it from that feed in a scratch consumer, serve a request,
  then unlist with the rollback command.
      Verified by the pasted commands and output, counts 0 to 1.
- [x] Record `rollback.md` with the executed unlist, the window, and the
  point of no return, and `reconciliation.md` with the hash and commit
  chain.
      Verified by the pasted output and the zero-tolerance rule.
- [x] Update `README.md`, `CHANGELOG.md`, and `ARCHITECTURE.md`.
      Verified by reading and `bash scripts/check-change.sh`.
- [x] Run `bash scripts/verify.sh` and the review-change checklist.
      Verified by exit code 0, 31 tests passed.
- [x] First release: cut `aimock-v0.1.0` from a green trunk tip, let the
  publish run finish, run `bash scripts/smoke.sh 0.1.0`, and run the
  reconciliation proof.
      Verified at release time. Run 46310585958 succeeded and returned
      `201 Created` from nuget.org; the package appeared on the gallery
      about three minutes later. `smoke.sh 0.1.0` against nuget.org
      printed `smoke: ok`. Link 2 of the proof held exactly: tag
      `aimock-v0.1.0` is commit `0f8bdfe`, and the published nuspec
      carries `commit="0f8bdfe…"`. Link 1 did NOT hold, and the reason is
      recorded in `REPO-FACTS.md`: nuget.org appends `.signature.p7s`, so
      the published package is never byte-identical to the uploaded one.
      The proof as written in `reconciliation.md` is therefore wrong, and
      the follow-up change `fix-reconciliation-proof` corrects it.
