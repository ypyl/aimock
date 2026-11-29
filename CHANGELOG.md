# Changelog

One entry per user-facing change, newest first, under `## Unreleased`. The rules
are in `AGENTS.md` under **Versions and changelog**.

## Unreleased

- aimock stands up: one .NET 10 minimal-API service mimicking OpenAI's
  `/v1/chat/completions` and `/v1/models`, with three modes — `fake`
  (deterministic in-memory answers), `record` (proxy a real upstream and save
  each exchange to `recordings/`), and `replay` (answer from recordings, no
  network, loud 404 on a miss). Streaming requests are rejected with a clear
  error. 8 tests cover the surface.
