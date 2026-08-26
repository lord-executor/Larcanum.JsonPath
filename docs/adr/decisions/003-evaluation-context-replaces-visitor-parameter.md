---
status: accepted
type: architecture
date: 2026-08-24
deciders: Lukas Angerer
consulted: Claude (Opus 5)
---

# The Evaluation Context Replaces the Visitor Parameter on `Apply`

## Context and Problem Statement

A filter expression may contain an **absolute** query: `$.store.book[?@.price < $.store.bicycle.price]` compares each book against a value found from the root of the document. Resolving `$` requires the root node.

`JsonPathSegment.Apply` and `JsonPathSelector.Apply` took `(JsonPathMatch<TNode> match, IJsonPathVisitor<TNode> visitor)`. Neither parameter carries the root: `match` is the node currently being visited, and the visitor is a stateless adapter over the representation. The root is known only in `JsonPathQuery.EvaluateWithPaths`, several frames above.

Filters also need more than the root — the options in force govern regular-expression limits at evaluation time — and they need a *richer* visitor than the navigation-only `IJsonPathVisitor<TNode>`, because comparing values means reading them.

The project brief asked that existing public API surfaces not change, which put this in direct tension with the cleanest fix.

## Decision Drivers

* [ADR 001](001-unconditional-normalized-path-tracking.md) established that there must be exactly **one** implementation of each selector and of the descendant walk; duplicated traversal is where conformance bugs hide.
* A public method that exists only to throw is a landmine.
* Whatever is threaded through evaluation will be threaded through *every* selector, so it should be one parameter, not three.
* The library is pre-1.0.

## Considered Options

* **Replace the parameter.** `Apply` takes `JsonPathEvaluationContext<TNode>` instead of `IJsonPathVisitor<TNode>`.
* **Add an overload.** Keep the two-parameter `Apply` and add a virtual context-taking one that defaults to it.
* **Disguise the context as a visitor.** Have an internal context type implement `IJsonPathVisitor<TNode>`, decorate the real visitor, and have `FilterSelector` recover it with a type test.
* **Put the root on `JsonPathMatch<TNode>`.**

## Decision Outcome

Chosen: **replace the parameter**, accepting the breaking change.

`JsonPathEvaluationContext<TNode>` carries the root, the visitor, the options, and — on demand — the `IJsonPathValueVisitor<TNode>` that filters require. `Apply` takes it in place of the visitor. This is the only breaking change in the milestone: `JsonPathQuery.Evaluate`, `EvaluateWithPaths`, `Parse` and both families of extension methods keep their signatures and construct the context internally, so no documented entry point moved.

The overload option was rejected on ADR 001's own reasoning. The dispatch does not stop at `JsonPathSelector`: `JsonPathSegment.ApplySelectors` and `DescendantSegment.Apply` call the selector overload, and `EvaluateWithPaths` calls the segment overload, so honouring the constraint would have meant two virtuals on each of two hierarchies plus a second `ApplySelectors`, each pair carrying an unwritten rule about which one must not be called. `FilterSelector`'s two-parameter overload would have had to throw. That is exactly the duplicated surface ADR 001 refused to create, traded for source compatibility on a method the README never invites anyone to call.

Disguising the context as a visitor preserves every signature and was a close second. It was rejected as too clever: a parameter named `visitor` that is secretly a context, recovered by a type test, is harder to follow than a parameter that says what it is — and the project's documentation habit is to make the awkward parts explicit rather than hide them.

Putting the root on `JsonPathMatch<TNode>` would have grown the hottest struct in the library and silently changed its record-struct equality to include the root.

### Consequences

* Good, because there is still one implementation of each selector and one descendant walk.
* Good, because everything evaluation needs now arrives in one parameter; adding the value-visitor requirement and the regex limits needed no further signature churn.
* Good, because the failure mode for a visitor that cannot read values is a single `NotSupportedException` naming that visitor, thrown once from `EvaluateWithPaths` when the query contains a filter — not an obscure failure inside a comparison.
* Good, because the context is where loop-invariant work can later be cached: an absolute sub-query in a filter has the same value for every node the filter tests.
* Bad, because it breaks any code that implemented `JsonPathSegment` or `JsonPathSelector`, or called `Apply` directly. Acceptable pre-1.0, and the same trade ADR 001 made on the same method.
* Neutral, because `IJsonPathVisitor<TNode>` — the documented extension point — is again untouched. Filter support is opted into through the separate `IJsonPathValueVisitor<TNode>`, so existing visitors keep working for every query that does not filter.

## More Information

* [RFC 9535 §2.3.5.1 — Syntax](https://datatracker.ietf.org/doc/html/rfc9535#section-2.3.5.1)
* Implementation: `src/JsonPath/JsonPathEvaluationContext.cs`, `src/JsonPath/IJsonPathValueVisitor.cs`, and the `Apply` methods across `src/JsonPath/*Selector.cs` / `*Segment.cs`
* Supersedes the signature described in [001](001-unconditional-normalized-path-tracking.md); the path-tracking decision itself still stands.
* Session log: [2026-08-24](../../notes/2026-08-24.md)
