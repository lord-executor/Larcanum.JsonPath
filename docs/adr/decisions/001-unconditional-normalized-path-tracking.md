---
status: accepted
type: architecture
date: 2026-08-22
deciders: Lukas Angerer
consulted: Claude (Opus 5)
---

# Unconditional Normalized-Path Tracking During Evaluation

## Context and Problem Statement

Implementing [RFC 9535 §2.7](https://datatracker.ietf.org/doc/html/rfc9535#section-2.7) Normalized Paths means producing, for every node a query matches, the canonical string identifying *where* that node lives — `$['store']['book'][0]['author']`.

A normalized path cannot be derived from the query string, and it cannot be reconstructed after the fact from the resulting node: `$[-3]` normalizes to a concrete index that depends on the array's length, and `$..*` normalizes to concrete member names that only exist while the traversal is standing on them. The information is available at exactly one moment — while a selector is picking a child out of a node — and nowhere else.

Before this change, `JsonPathSelector.Apply` and `JsonPathSegment.Apply` took and returned bare `TNode` values. The question was how to get the path information out of them without ending up with two divergent implementations of the same RFC semantics.

## Decision Drivers

* There must be exactly **one** implementation of each selector and of the descendant walk. Duplicated traversal logic is precisely where RFC conformance bugs hide, and the descendant segment's preorder, depth-first, stack-based walk is the most intricate code in the library.
* The public API surface should stay small: one `Apply` per type, not two.
* `GetAll`/`Evaluate` — the overwhelmingly common case — must not pay for building path *strings* it never uses.
* JSON documents in practice are shallow. Path length is bounded by nesting depth, not by document size.

## Considered Options

* **Always track paths.** `Apply` takes and returns `JsonPathMatch<TNode>` (node + its `NormalizedPath`); node-only `Evaluate` projects `.Node` off the same result.
* **Two parallel implementations.** Keep the existing node-only `Apply` and add a second `ApplyWithPath` to every selector and segment.
* **Opt-in flag.** Thread a `bool trackPaths` through evaluation and skip path construction when it is false.
* **Return locations, not nodes.** Have selectors yield only the step they took (member name or index) and let the caller re-fetch each node from the visitor.

## Decision Outcome

Chosen: **always track paths**, accepting the cost unconditionally.

The cost is one small object allocation per *visited* node — for a descendant segment that means every node walked, not only the ones selected. It is not a string, and no string is ever built unless a caller asks for one. `NormalizedPath` is a parent-linked chain, so `Append` is O(1) and shares the whole prefix; `ToString()` renders the chain iteratively and caches the result.

For any reasonable document this is not a bottleneck, and it is not the kind of cost that degrades sharply — it scales with nodes visited, which is what evaluation already does.

The rejected options each traded that allocation for something worse. Two implementations doubles the surface where RFC conformance can drift, on the most intricate code in the library. The opt-in flag has the same problem in a less honest form, since the "off" path still has to exist and stay correct. Returning locations instead of nodes forces a second lookup per selected node — and for `JsonElement`, `TryGetProperty` is a linear scan over members, so a wildcard over a wide object would go quadratic to save one allocation per node.

### Consequences

* Good, because there is one evaluator. Selector and segment semantics are validated against the RFC once, not twice.
* Good, because any custom `IJsonPathVisitor<TNode>` implementation gets normalized paths for free — paths are derived purely from the names and indices the selectors traverse, so nothing about them is representation-specific.
* Good, because `GetAll`/`Evaluate` never render a path to a string, so the common case pays an allocation but no formatting or copying.
* Bad, because callers who only ever use `GetAll` still pay that per-visited-node allocation.
* Bad, because it was a breaking change to the public `Apply` signature on `JsonPathSegment` and `JsonPathSelector`. Acceptable pre-1.0; `IJsonPathVisitor<TNode>`, the documented extension point, was untouched.
* Neutral, because the decision is reversible. Splitting into two code paths later would not change the public `Evaluate`/`GetAll`/`GetAllWithPaths` surface, so it can be revisited if a profile ever justifies it.

## More Information

* [RFC 9535 §2.7 — Normalized Paths](https://datatracker.ietf.org/doc/html/rfc9535#section-2.7)
* Implementation: `src/JsonPath/NormalizedPath.cs`, `src/JsonPath/JsonPathMatch.cs`, and the `Apply` methods across `src/JsonPath/*Selector.cs` / `*Segment.cs`
* User-facing documentation: the "Normalized paths" section of `README.md`
* Session log: [2026-08-22](../../notes/2026-08-22.md)
