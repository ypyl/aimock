# Tasks

- [x] Write the GitHub Actions workflow that runs `bash scripts/verify.sh`
  on every push and by hand.
      Verified by a green run on this change's branch.
- [x] Fill the CI block in AGENTS.md with the four commands, each one run
  on this change's branch.
      Verified by `bash scripts/check-change.sh` and by running them.
- [x] Update the Environments and Secrets Project facts.
      Verified by reading the section.
- [x] Run `bash scripts/verify.sh` before committing.
      Verified by exit code 0.
- [ ] Push the branch, wait for the run, and record the run URL and
  conclusion in the archive commit.
      Verified by `gh run list --branch` showing a completed run.
