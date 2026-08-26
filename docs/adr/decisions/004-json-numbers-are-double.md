---
status: accepted
type: architecture
date: 2026-08-24
deciders: Lukas Angerer
consulted: Claude (Opus 5)
---

# JSON Numbers Are Modelled as `double` in Filter Comparisons

## Context and Problem Statement

Filter comparisons need a numeric type. `@.price < 10` has to compare a number read out of the document against a number written into the query, and `length()` and `count()` have to produce numbers that can be compared the same way.

JSON itself does not bound numeric precision. [RFC 9535 §2.1](https://datatracker.ietf.org/doc/html/rfc9535#section-2.1) leans on I-JSON, which recommends staying inside the interoperable range −(2<sup>53</sup>)+1 to (2<sup>53</sup>)−1, and [§2.3.5.2.2](https://datatracker.ietf.org/doc/html/rfc9535#section-2.3.5.2.2) says that numbers *outside* that range compare in an implementation-specific way. So the RFC leaves the choice open, but the choice is observable.

This is a separate question from indices. Index and slice bounds are exact 64-bit integers checked against the interoperable range, because the grammar admits `$[9007199254740991]` and the compliance suite tests it.

## Decision Drivers

* `IJsonPathValueVisitor<TNode>` is a public extension point; whatever type it exposes is what every future visitor has to produce.
* Both built-in representations must be able to supply the type cheaply.
* `1 == 1.0` must be true — the RFC compares numbers by value, not by JSON spelling.
* The library's stated goal is a small, dependency-free implementation.

## Considered Options

* **`double`.**
* **`decimal`.**
* **A discriminated numeric type** carrying `long` or `double`, promoting only when needed.
* **Raw JSON text,** compared by a custom arbitrary-precision routine.

## Decision Outcome

Chosen: **`double`**, exposed as `IJsonPathValueVisitor<TNode>.GetNumber`.

It is the type JSON's own specification points at, both `JsonElement.GetDouble()` and `JsonNode` supply it directly, and value equality across spellings falls out for free. The cost is that integers beyond 2<sup>53</sup> lose precision, so `9007199254740993 == 9007199254740992` evaluates to true. That is precisely the case §2.3.5.2.2 hands to the implementation, and the compliance suite does not test it.

`decimal` was rejected because it is not a superset: it has more integral precision but a far smaller exponent range, so `1e400` — legal JSON — becomes unrepresentable, trading a rare inaccuracy for an outright failure. The discriminated type was rejected as disproportionate: it doubles the surface of every comparison arm and pushes the complexity into every third-party visitor, to fix a case the RFC explicitly declines to specify. Comparing raw text would mean writing arbitrary-precision numeric comparison, in a library whose selling point is that it has no dependencies.

### Consequences

* Good, because a visitor implementation is a one-liner for any representation that can produce a `double`.
* Good, because cross-spelling equality (`1`, `1.0`, `1e0`) is automatic.
* Good, because the whole compliance suite passes with it.
* Bad, because two distinct large integers can compare equal inside a filter. Documented under Limitations in `README.md`.
* Neutral, because it does not affect indices or slice bounds, which are exact over the full range the RFC requires.
* Neutral, because widening later — by adding a `TryGetInt64` fast path used when both operands are integral — would be additive to the interface via a default implementation, not a break.

## More Information

* [RFC 9535 §2.3.5.2.2 — Comparisons](https://datatracker.ietf.org/doc/html/rfc9535#section-2.3.5.2.2)
* [RFC 7493 — The I-JSON Message Format](https://datatracker.ietf.org/doc/html/rfc7493)
* Implementation: `src/JsonPath/IJsonPathValueVisitor.cs`, `src/JsonPath/Filters/JsonPathValueComparer.cs`
* Session log: [2026-08-24](../../notes/2026-08-24.md)
