# Larcanum.JsonPath

A lightweight, zero-dependency (beyond `System.Text.Json`) JSONPath implementation of [RFC 9535](https://datatracker.ietf.org/doc/html/rfc9535) for modern .NET.

> **Status:** early-stage where selectors (`?...`) and function extensions (`length()`, `count()`, ...) are intentionally not implemented yet — see [Limitations](#limitations).

## Why this library

`System.Text.Json` gives you two, fairly different ways to work with JSON:

- **`JsonElement`** — the immutable, read-only view over already-parsed JSON, optimized for *reading*.
- **`JsonNode`** (and `JsonObject`/`JsonArray`/`JsonValue`) — the mutable DOM representation, meant for *building and editing* JSON.

Both are "the" way to work with JSON in .NET depending on what you're doing, and neither has built-in support for querying into a document with a path expression. If you want "give me the `price` of every book under `$.store.book[*]`", you're writing a manual recursive walk by hand — twice, once for each representation, because their APIs don't share a common shape.

`Larcanum.JsonPath` solves that with a single JSONPath query engine that works identically against both representations (and can be extended to others — see [Extension Points](#extension-points)), exposed through simple extension methods.

## Quick start

```csharp
using System.Text.Json;
using Larcanum.JsonPath;

var json = """
    [
        { "foo": 42, "bar": "Hello" },
        { "foo": 666 },
        { "bar": "World", "baz": true }
    ]
    """;

var element = JsonSerializer.Deserialize<JsonElement>(json);

element.Get<long>("$[0].foo");        // 42 — throws if there are 0 or more than 1 matches
element.GetFirst<string>("$..bar");   // "Hello" — returns default(T) if there is no match
element.GetAll("$[0,1]");             // IEnumerable<JsonElement> with the first two array elements
```

The exact same methods — `Get<T>`, `GetFirst<T>`, `GetAll`, `GetAllWithPaths` — exist for `JsonNode?`, with identical semantics:

```csharp
using System.Text.Json.Nodes;
using Larcanum.JsonPath;

var node = JsonNode.Parse(json);

node.Get<long>("$[0].foo");
node.GetFirst<string>("$..bar");
node.GetAll("$[0,1]");
```

| Method | Behavior |
| --- | --- |
| `Get<T>(path)` | Evaluates `path` and deserializes the **single** matching value to `T`. Throws `InvalidOperationException` if there are zero or more than one matches. |
| `GetFirst<T>(path)` | Evaluates `path` and deserializes the **first** matching value to `T`. Returns `default(T)` if there is no match. |
| `GetAll(path)` | Evaluates `path` and returns **every** matching value as `IEnumerable<JsonElement>` / `IEnumerable<JsonNode?>`. |
| `GetAllWithPaths(path)` | Like `GetAll`, but pairs every matching value with the [normalized path](#normalized-paths) of where it was found. |

A malformed query throws `JsonPathParseException`, which carries a `Position` pointing at the offending character.

## Supported JSONPath syntax

Everything in [RFC 9535](https://datatracker.ietf.org/doc/html/rfc9535) except filter selectors and function extensions (see [Limitations](#limitations)):

| Syntax | Selector | Meaning |
| --- | --- | --- |
| `$` | — | The root node itself. |
| `.name` / `['name']` / `["name"]` | Name | The value of object member `name`. Quoted forms support the RFC's escape sequences, including `\uXXXX`. |
| `.*` / `[*]` | Wildcard | Every member value of an object, or every element of an array. |
| `[n]` | Index | The array element at index `n`. Negative indices count from the end (`[-1]` is the last element). |
| `[start:end:step]` | Slice | A range of array elements, with Python-style slice semantics (all three parts optional). |
| `[sel1, sel2, ...]` | Union | Multiple selectors combined; results are concatenated in the order the selectors are listed. |
| `..name` / `..[...]` / `..*` | Descendant segment | Applies the wrapped selector(s) to the current node **and recursively to every descendant**, in preorder, depth-first order. |

```csharp
element.GetAll("$.store.book[*].author");  // every book's author, in document order
element.GetAll("$..price");                // every "price" field, at any depth
element.GetAll("$..book[-1]");             // the last book in every "book" array, at any depth
element.GetAll("$[1:5:2]");                // every 2nd array element from index 1 up to (excl.) 5
```

## Normalized paths

A query says *what* to look for; it doesn't say *where* the things it found actually live. `$..author` matches four nodes in the bookstore document above, and the query string itself tells you nothing about which four. [RFC 9535 §2.7](https://datatracker.ietf.org/doc/html/rfc9535#section-2.7) defines the canonical answer: a **Normalized Path** — bracket notation only, single-quoted member names, non-negative indices — such as `$['store']['book'][0]['author']`. Every node in a document has exactly one Normalized Path, and applying it to that document selects exactly that one node again.

`GetAllWithPaths` returns each match together with its normalized path:

```csharp
foreach (var match in element.GetAllWithPaths("$..author"))
{
    Console.WriteLine($"{match.Path} = {match.Node}");
}

// $['store']['book'][0]['author'] = Nigel Rees
// $['store']['book'][1]['author'] = Evelyn Waugh
// $['store']['book'][2]['author'] = Herman Melville
// $['store']['book'][3]['author'] = J. R. R. Tolkien
```

`match.Node` is exactly what `GetAll` would have returned; `match.Path` is a `NormalizedPath`, which is immutable, compares and hashes by value, and renders the canonical string from `ToString()` — so paths can be used directly as dictionary keys, to de-duplicate a nodelist, or to hand a caller a stable reference back into the document.

Normalizing is a rewrite, not a copy of the query you wrote: whatever spelling got you to a node, the path you get back is the one canonical spelling of that node's location.

| Query | Argument | Normalized path |
| --- | --- | --- |
| `$.a` | `{"a": 1}` | `$['a']` |
| `$[-3]` | an array of length 5 | `$[2]` |
| `$.a.b[1:2]` | `{"a": {"b": [10, 11, 12]}}` | `$['a']['b'][1]` |
| `$["\u000B"]` | `{"\u000B": 1}` | `$['\u000b']` |

That last row is the escaping rule: a member name is escaped in *one and only one* way, so `\b`, `\f`, `\n`, `\r`, `\t`, `\'` and `\\` always use their shorthand, the remaining control characters always use a lower-case `\u00xx`, and everything else — including `"` and `/`, which the general string grammar *permits* to be escaped — is emitted verbatim.

Custom visitors get the same thing from `JsonPathQuery.EvaluateWithPaths(root, visitor)`, which returns `List<JsonPathMatch<TNode>>`.

## Limitations

- **Filter selectors are not supported** (`$..book[?@.price < 10]`). Parsing a query containing `?` inside a bracketed selection throws `JsonPathParseException` with a message that says so explicitly, rather than a generic syntax error.
- **Function extensions are not supported** (`length()`, `count()`, `match()`, `search()`, `value()`), since they only appear inside filter expressions.
- Indices and slice bounds are `int` (32-bit), not the RFC's arbitrary-precision integers — more than sufficient for anything that fits in a .NET array or `JsonArray`, but worth knowing if you're porting queries from another implementation.
- Evaluation is eager: each segment's results are fully materialized into a `List<TNode>` before the next segment runs; there is no streaming/pull-based evaluation.
- Targets `net10.0` only — there's no multi-targeting down to older TFMs yet.

None of this is a permanent design constraint — filter selectors and function extensions are the natural next milestone; they were deliberately scoped out to keep the first version's grammar, AST, and evaluator small and easy to validate against the RFC.

## Architecture & extension points

A query is parsed into a small AST: `JsonPathQuery.Parse(path)` returns a `JsonPathQuery`, which is just an ordered list of `JsonPathSegment`s (`ChildSegment` or `DescendantSegment`), each carrying a list of `JsonPathSelector`s (`NameSelector`, `WildcardSelector`, `IndexSelector`, `SliceSelector`). Both `JsonPathSegment` and `JsonPathSelector` expose an `Apply<TNode>` method that does the actual work of navigating one JSON node. `Apply` takes and returns `JsonPathMatch<TNode>` — a node paired with its [normalized path](#normalized-paths) — so that a selector, which is the only thing that knows *which* member or index it picked, is also the thing that extends the path by that step.

Segments and selectors are deliberately kept as two independent hierarchies rather than combined into one:

- **It mirrors the RFC's own grammar.** Per [Section 2.5](https://datatracker.ietf.org/doc/html/rfc9535#section-2.5), `segment = child-segment / descendant-segment`, and both segment kinds wrap the *same* selector grammar — any selector is legal in either segment kind (`$['a',0,1:3]` and `$..['a',0,1:3]` both mix name/index/slice selectors freely). That's *how deep to look* (child vs. descendant) crossed with *what to pick out of a node* (name/wildcard/index/slice) — two orthogonal choices. Mapping the AST 1:1 onto that keeps both hierarchies small and closed, instead of a combinatorial cross-product (`ChildNameSegment`, `DescendantNameSegment`, `ChildIndexSegment`, ...).
- **The two axes have genuinely different algorithms.** Child scope applies each selector once to each input node. Descendant scope is a preorder, depth-first recursive walk that applies the *same* selector list at every level it visits. That recursion is a property of *where you look*, not of any individual selector — a `NameSelector` has no notion of "recursion," it only ever answers "given one object node, what's the value of this member." Keeping the recursive-descent logic in exactly one place (`DescendantSegment.Apply`) keeps each selector trivial.
- **It composes instead of multiplying.** Because both segment types expose the same `IReadOnlyList<JsonPathSelector>` shape, `DescendantSegment` reuses the exact same selector-application logic that `ChildSegment` uses at every level it visits. Segment = traversal strategy, selector = extraction strategy, composed rather than cross-multiplied.

Crucially, `Apply<TNode>` never touches `JsonElement` or `JsonNode` directly. It navigates purely through `IJsonPathVisitor<TNode>`:

```csharp
public interface IJsonPathVisitor<TNode>
{
    JsonPathNodeKind GetKind(TNode node);
    bool TryGetProperty(TNode node, string name, out TNode value);
    int GetArrayLength(TNode node);
    TNode GetArrayItem(TNode node, int index);
    IEnumerable<KeyValuePair<string, TNode>> GetObjectMembers(TNode node);
}
```

`JsonElementVisitor` and `JsonNodeVisitor` are the two built-in implementations — each is a small, self-contained adapter (under 50 lines) translating those five operations into the corresponding `JsonElement`/`JsonNode` API calls. This is the extension point: **JSONPath support for a new JSON representation (e.g. MongoDB's `BsonValue`, or a custom document model) is a matter of implementing `IJsonPathVisitor<TYourNodeType>`**, then evaluating with it directly:

```csharp
var query = JsonPathQuery.Parse("$..price");
var results = query.Evaluate(root, MyCustomVisitor.Instance);          // List<TYourNodeType>
var located = query.EvaluateWithPaths(root, MyCustomVisitor.Instance); // List<JsonPathMatch<TYourNodeType>>
```

Normalized paths come for free with a new visitor: they are derived entirely from the member names and indices the selectors traverse, so nothing about them is representation-specific.

`JsonElementVisitor.cs` is the best starting point to copy from — it's the simplest of the two built-in visitors, since `JsonElement` has no notion of a distinguished `null` node the way `JsonNode?` does.

## License

[MIT](LICENSE)
