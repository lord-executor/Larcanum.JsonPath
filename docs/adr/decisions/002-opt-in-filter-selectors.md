---
status: accepted
type: architecture
date: 2026-08-24
deciders: Lukas Angerer
consulted: Claude (Opus 5)
---

# Filter Selectors Are Opt-In

## Context and Problem Statement

Filter selectors ([RFC 9535 §2.3.5](https://datatracker.ietf.org/doc/html/rfc9535#section-2.3.5)) and the function extensions they contain (§2.4) are not another selector — they are an expression language embedded in the query string, with comparisons, boolean operators, sub-queries, function calls and regular expressions.

That changes what a JSONPath query *is*, from a navigation path into a small program. [§4](https://datatracker.ietf.org/doc/html/rfc9535#section-4) is explicit about the consequences: regular expressions invite catastrophic backtracking, nested expressions invite stack exhaustion, and a filter inside a descendant segment can be superlinear in document size. Many applications build queries from user input, or evaluate queries supplied by a caller.

Before this change, every query string the parser accepted was navigation-only, and a `?` was rejected outright. The question was whether adding filters should silently widen what an existing caller's `JsonPathQuery.Parse(untrustedInput)` accepts.

## Decision Drivers

* An application that upgrades the package should not silently acquire a new attack surface in code it did not change.
* The feature has to be genuinely easy to turn on, or it is not a feature.
* Configuration must not be mutable shared state that a concurrent parse can observe half-updated.
* The limits that make filters safe (nesting depth, pattern size, match timeout) belong in the same place as the switch that enables them.

## Considered Options

* **Opt-in.** Filters are rejected unless `JsonPathOptions.AllowFilterSelectors` is set.
* **On by default.** Match the RFC's surface exactly, and leave hardening to the caller.
* **Opt-out.** On by default, with a switch to disable them.
* **A separate parser entry point,** e.g. `JsonPathQuery.ParseWithFilters(path)`.

## Decision Outcome

Chosen: **opt-in**, through an immutable `JsonPathOptions` with a replaceable static `Default`.

Enabling filters process-wide is a single statement, which is what the brief asked for:

```csharp
JsonPathOptions.Default = new JsonPathOptions { AllowFilterSelectors = true };
```

The options object is immutable and `Default` is *replaced* rather than mutated, so a parse running concurrently with the assignment sees either the old configuration or the new one, never a torn mixture. `JsonPathQuery.Parse(path, options)` takes options explicitly for callers that would rather not touch global state, and a parsed query remembers the options it was parsed with, so the evaluation-time limits cannot drift away from the parse-time ones.

Rejecting a filter is a `JsonPathParseException` whose message names the switch, so the failure is self-explaining rather than a generic syntax error.

Defaulting to on was rejected because the upgrade would be silent: the same call, on the same untrusted input, would begin accepting a strictly larger language. Opt-out has the same problem in a politer form. A separate entry point cannot express the accompanying limits, and would have to be duplicated across every convenience method (`Get`, `GetFirst`, `GetAll`, `GetAllWithPaths`, on two representations).

### Consequences

* Good, because upgrading cannot widen what an existing call site accepts.
* Good, because the limits (`MaxFilterDepth`, `MaxRegexLength`, `RegexTimeout`) and the function registry live next to the switch, so hardening is configured in one object.
* Good, because immutability makes the global safe to read from many threads without locking.
* Bad, because the extension methods read `JsonPathOptions.Default`, so the ergonomic API depends on process-wide state. A test that needs filters must either parse explicitly with options or accept that it is mutating something shared — the library's own tests always do the former.
* Bad, because this deviates from the RFC's plain reading, where a conforming implementation simply supports filters. The deviation is a deliberate safety default, and it is documented in `README.md`.
* Neutral, because the decision is reversible: flipping the default later is a one-line change that only widens what is accepted.

## More Information

* [RFC 9535 §2.3.5 — Filter Selector](https://datatracker.ietf.org/doc/html/rfc9535#section-2.3.5)
* [RFC 9535 §4 — Security Considerations](https://datatracker.ietf.org/doc/html/rfc9535#section-4)
* Implementation: `src/JsonPath/JsonPathOptions.cs`, `src/JsonPath/JsonPathParser.cs`
* Related: [003 — Evaluation Context Replaces the Visitor Parameter](003-evaluation-context-replaces-visitor-parameter.md)
* Session log: [2026-08-24](../../notes/2026-08-24.md)
