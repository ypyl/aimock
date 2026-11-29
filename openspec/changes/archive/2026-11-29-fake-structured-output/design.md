# Design

## Context

`FakeResponses.ChatCompletion` builds the whole fake answer from the parsed
request body: model, id (hash of the raw bytes), and the echoed last user
message. It never reads `response_format`. Record and replay are byte-exact
and stay out of this design entirely. See proposal.md for motivation.

## Goals / Non-Goals

**Goals:**

- The fake answer for a structured output request parses as JSON and conforms
  to the request's schema, so strict OpenAI clients work against fake mode.
- Deterministic: the same request yields the same content. No randomness, no
  clocks in the generated JSON.
- No new dependency.

**Non-Goals:**

- Realistic values (names, dates). The content carries fixed minimal values;
  realism can be added later as a value-substitution pass.
- Full JSON Schema validation. The walker covers the keywords OpenAI
  structured outputs use: `type`, `properties`, `required`, `items`, `enum`,
  `const`, and `$defs`/`$ref` if present.
- Streaming, the Responses API, or tool-call schemas.

## Decisions

**Minimal-instance walker, not a fake-data library.** Bogus fakes typed .NET
objects from hand-written rules; it has no schema-driven mode, and a bridge
would be larger than the walker itself. A library would also bring randomness
that fights the determinism tests rely on. The walker is ~100 lines of
System.Text.Json code with no dependency. Alternative rejected in
conversation with the human.

**Fixed values per type.** string → the property name, integer/number → 0,
boolean → false, enum → first value, const → the const, array → one item of
`items`, object → recurse over `required`. Identical requests produce
identical bytes, which keeps the response id stable and lets tests assert
exact content.

**Only required properties are emitted.** OpenAI strict schemas set
`additionalProperties: false`, so extra properties would violate the schema.
Properties not in `required` are skipped.

**Placement.** A new internal static class `SchemaInstances` in its own file
under `src/Aimock`, called from `FakeResponses.ChatCompletion` when
`response_format.type` is `json_schema` or `json_object`. The endpoint and
routing code do not change.

**Unsupported keywords.** Combinators (`anyOf`, `oneOf`, `allOf`) and
unrecognized types fall back to a permissive empty object. The fallback keeps
the content parseable JSON, which is the contract that matters for a mock.
Marked with a `shortcut:` comment and an upgrade trigger.

## Risks / Trade-offs

- [A schema outside the supported subset can get content that violates it]
  → Acceptable for a mock; the shortcut marker names the trigger. Tests use
  realistic OpenAI strict schemas.
- [`$ref` cycles could recurse forever] → The walker tracks visited
  references and stops by emitting the fallback value.
- [Determinism claims a stable id, but `created` is a clock value] → Existing
  behavior, unchanged; the requirement only pins the id.
