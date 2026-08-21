# Larcanum.JsonPath

A lightweight, zero-dependency (beyond System.Text.Json) JSONPath implementation according to [RFC 9535](https://datatracker.ietf.org/doc/html/rfc9535#name-root-identifier) for .NET, targeting modern .NET.

## Implementation Details

### Segments and Selectors

A parsed query is an ordered list of `JsonPathSegment`s (`ChildSegment` or `DescendantSegment`), and each segment carries a list of `JsonPathSelector`s (`NameSelector`, `WildcardSelector`, `IndexSelector`, `SliceSelector`). These two hierarchies are build as independent dimensions rather than combined into one, for a few reasons:

- **It mirrors the RFC's own grammar.** Per [Section 2.5](https://datatracker.ietf.org/doc/html/rfc9535#section-2.5), `segment = child-segment / descendant-segment`, and both segment kinds wrap the *same* selector grammar. Any selector is legal in either segment kind — `$['a',0,1:3]` and `$..['a',0,1:3]` both mix name/index/slice selectors freely. The grammar is already telling us these are orthogonal choices: *how deep to look* (child vs. descendant) crossed with *what to pick out of a node* (name/wildcard/index/slice). Mapping the AST 1:1 onto that keeps both hierarchies small and closed, instead of a combinatorial cross-product (`ChildNameSegment`, `DescendantNameSegment`, `ChildIndexSegment`, `DescendantIndexSegment`, ...).
- **The two axes have genuinely different algorithms.** Child scope applies each selector once to each input node. Descendant scope is a preorder, depth-first recursive walk that applies the *same* selector list at every level it visits. That recursion — visit the node itself, then recurse into array elements or object members in order — is a property of *where you look*, not of any individual selector; a `NameSelector` has no notion of "recursion" it only ever answers "given one object node, what's the value of this member." Keeping the recursive-descent logic in exactly one place (`DescendantSegment`'s descendant traversal) rather than smearing it across every selector implementation keeps each selector trivial and avoids duplicating the traversal order rules.
- **It composes instead of multiplying.** Because both segment types expose the same `IReadOnlyList<JsonPathSelector>` shape, the descendant traversal reuses the exact same selector-application logic that the child segment uses at each level it visits. Segment = traversal strategy, selector = extraction strategy, and the evaluator composes the two rather than each selector needing to know about both scopes.
