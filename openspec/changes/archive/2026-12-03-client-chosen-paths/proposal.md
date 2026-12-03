# aimock answers the path a client builds (L1)

## Why

A client's base URL is not always aimock's. Azure OpenAI serves the same
operations under `/openai/v1/chat/completions`, or under
`/openai/deployments/{deployment}/chat/completions?api-version=...`, and a
gateway often inserts a stage segment such as `/openai/development/v1`. Only
`/v1/chat/completions` and `/v1/responses` are mapped today, so those clients
get a 404 and the tester has to rewrite the client's base URL before aimock is
any use. The mock exists to sit behind the client unchanged.

## What Changes

- Chat completions are answered at **any** request path whose last two segments
  are `chat/completions`, whatever precedes them. `/openai/v1/...`,
  `/openai/development/v1/...`, and `/openai/deployments/{deployment}/...` all
  reach the same handler with the same answer, and the query string is ignored.
- Responses are answered at **any** request path whose last segment is
  `responses`, on the same terms.
- `/v1/chat/completions` and `/v1/responses` keep working unchanged; they are
  just one shape of the same match.
- One setting, `Aimock:AcceptAnyBasePath`, chooses between the open match
  (default `true`) and the exact `/v1/...` paths only. A project that wants an
  unknown path to 404 sets it to `false`.
- A request whose path ends in neither suffix is answered 404 with a body that
  names the two paths aimock does serve.
- Record and replay are untouched by routing: the request hash still decides a
  replay, and record still forwards the body to the configured upstream base,
  which already carries whatever path the upstream needs.

## Routing

0. **Observable behavior:** the chat-completions and responses operations
   answer at request paths they reject today.
1. **Undoable:** one commit reverts it. No data moves, no stored recording
   changes, no published contract changes.
2. **Machine-provable:** a test posts the same request to each path shape and
   asserts the same answer, posts an unrelated path and asserts 404, and runs
   with the setting off and asserts `/v1/...` still answers while an
   `/openai/...` path does not.
3. **Outside dependencies:** the endpoint surface is described by
   `openspec/specs/chat-completions` and `openspec/specs/responses`, which this
   change extends by delta. Nothing else reads the path: no published API
   version, no schema, no permission model.

Level: L1, the highest any answer justifies.

## Capabilities

**Modified Capabilities:**

- `chat-completions`: gains the path-matching requirement and the setting that
  narrows it.
- `responses`: gains the path-matching requirement for its own operation.

## Impact

- `src/Aimock/AimockEndpoints.cs`: the two mapped routes become one catch-all
  that dispatches on the path suffix.
- `src/Aimock/AimockOptions.cs` and `src/Aimock.Host/appsettings.json`: the new
  setting.
- `tests/Aimock.Tests/ChatCompletionsTests.cs`,
  `tests/Aimock.Tests/ResponsesTests.cs`: one test per scenario.
- `README.md` endpoints section and `CHANGELOG.md` under `## Unreleased`.
- No new dependency.
- Out of scope, and named so the next change can pick them up: the models list
  and health endpoints stay at their exact paths, so an Azure client that
  fetches `{endpoint}/openai/models` still gets a 404; record mode does not
  forward the caller's query string upstream, so an upstream that requires
  `api-version` needs it set through the upstream base URL instead.

## Approval

- Gate: L1 delta spec
- Approved by: Yauhen Pyl
- Approved at: 2026-12-03
- Artifact: openspec/changes/client-chosen-paths/specs/chat-completions/spec.md sha256:2e73548859f7d5a1842bd5dc73e5ac4bb4e1fa430907a21ce5e5e3bbc41b98a8
- Artifact: openspec/changes/client-chosen-paths/specs/responses/spec.md sha256:89746b4b427d03fafb8b33ebfdbc4346167d3281d027ba44401031d673056896
- Artifact: openspec/changes/client-chosen-paths/proposal.md sha256:9de7e7d0ba9af6fa430d11631116c91620db6cf70c4ac6cd91d0897902d5d3eb
- Words: "(none)"
