# Larcanum.JsonPath

A lightweight, zero-dependency (beyond `System.Text.Json`) JSONPath implementation of [RFC 9535](https://datatracker.ietf.org/doc/html/rfc9535) for modern .NET.

> **Status:** feature-complete against RFC 9535 and passing the full [JSONPath Compliance Test Suite](https://github.com/jsonpath-standard/jsonpath-compliance-test-suite) (703 cases). Filter selectors are **opt-in** — see [Filter selectors](#filter-selectors).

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

Everything in [RFC 9535](https://datatracker.ietf.org/doc/html/rfc9535). Filter selectors need to be [enabled](#filter-selectors) first:

| Syntax | Selector | Meaning |
| --- | --- | --- |
| `$` | — | The root node itself. |
| `.name` / `['name']` / `["name"]` | Name | The value of object member `name`. Quoted forms support the RFC's escape sequences, including `\uXXXX`. |
| `.*` / `[*]` | Wildcard | Every member value of an object, or every element of an array. |
| `[n]` | Index | The array element at index `n`. Negative indices count from the end (`[-1]` is the last element). |
| `[start:end:step]` | Slice | A range of array elements, with Python-style slice semantics (all three parts optional). |
| `[sel1, sel2, ...]` | Union | Multiple selectors combined; results are concatenated in the order the selectors are listed. |
| `..name` / `..[...]` / `..*` | Descendant segment | Applies the wrapped selector(s) to the current node **and recursively to every descendant**, in preorder, depth-first order. |
| `[?expr]` | [Filter](#filter-selectors) | Every child of an array or object for which `expr` holds. Opt-in. |

```csharp
element.GetAll("$.store.book[*].author");  // every book's author, in document order
element.GetAll("$..price");                // every "price" field, at any depth
element.GetAll("$..book[-1]");             // the last book in every "book" array, at any depth
element.GetAll("$[1:5:2]");                // every 2nd array element from index 1 up to (excl.) 5
```

## Filter selectors

`$..book[?@.price < 10]` picks out the books that cost less than ten. A filter expression is evaluated once per child of the node the filter is applied to, with `@` bound to that child and `$` bound to the root of the whole document.

Filters are a small expression language of their own, and [RFC 9535 §4](https://datatracker.ietf.org/doc/html/rfc9535#section-4) is blunt about the attack surface they add: regular expressions invite catastrophic backtracking, and nested expressions invite stack exhaustion. So they are **off by default** — a query containing `?` is rejected with a `JsonPathParseException` unless you ask for them. Enabling them process-wide is one statement:

```csharp
JsonPathOptions.Default = new JsonPathOptions { AllowFilterSelectors = true };

element.GetAll("$..book[?@.price < 10].title");
```

Or per query, leaving the global default alone:

```csharp
var options = new JsonPathOptions { AllowFilterSelectors = true };
var query = JsonPathQuery.Parse("$..book[?@.price < 10]", options);
var results = query.Evaluate(element, JsonElementVisitor.Instance);
```

`JsonPathOptions` is immutable, so `Default` is *replaced* rather than mutated and a concurrent parse can never observe a half-updated configuration. A query remembers the options it was parsed with, and evaluates under them.

| | |
| --- | --- |
| `@` / `$` | The current node / the document root. |
| `==` `!=` `<` `<=` `>` `>=` | Comparison. Only two numbers or two strings are ordered; anything else is simply false. |
| `&&` `\|\|` `!` | Conjunction, disjunction, negation. `&&` binds tighter than `\|\|`. |
| `(...)` | Grouping. |
| `@.a` | On its own, an **existence test**: true when the query selects at least one node. |

Two things routinely surprise people, and both are the RFC being deliberate rather than the library being odd:

- **A missing member is `Nothing`, which is not `null`.** `Nothing == Nothing` is true, so `$[?@.a == @.b]` selects an object that has *neither* member. But `Nothing` compares false under every ordering operator, which means `!(@.a < 1)` is **not** the same as `@.a >= 1` — the former also picks up objects with no `a` at all.
- **A literal is not a test.** `$[?1]` has no parse, because a value never converts to a truth value.

### Function extensions

The five functions of [§2.4](https://datatracker.ietf.org/doc/html/rfc9535#section-2.4) are available inside filters:

| Function | Result |
| --- | --- |
| `length(value)` | Unicode scalar values in a string, elements in an array, or members in an object; `Nothing` otherwise. |
| `count(nodes)` | How many nodes a query selected. |
| `value(nodes)` | The value of the single selected node, or `Nothing`. |
| `match(string, pattern)` | Whether the **whole** string matches. |
| `search(string, pattern)` | Whether **any substring** matches. |

Argument and result types are checked while the query is parsed, so mistakes surface as a `JsonPathParseException` rather than as a filter that quietly matches nothing. `length(@.books[*])` is rejected because `length` needs a single value and `@.books[*]` is not a singular query; `$[?length(@.a)]` is rejected because a length is a value, not a test.

Patterns are [I-Regexp](https://datatracker.ietf.org/doc/html/rfc9485), a small portable subset — no `\d`, `\w`, `\s`, backreferences or look-around. Patterns are validated against that grammar, translated to the .NET dialect and compiled with `RegexOptions.NonBacktracking`, whose matching time is linear in the input, so a hostile pattern cannot melt a CPU. An unusable pattern makes the function false rather than throwing, because the pattern may come from the queried document (`match(@.text, @.pattern)`) rather than from the query.

### Custom functions

Derive from `JsonPathFunction` and hand the parser an extended registry:

```csharp
public sealed class IsEvenFunction : JsonPathFunction
{
    public override string Name => "is_even";
    public override JsonPathFunctionType ReturnType => JsonPathFunctionType.Logical;
    public override IReadOnlyList<JsonPathFunctionType> ParameterTypes { get; } = [JsonPathFunctionType.Value];

    public override JsonPathFunctionValue<TNode> Invoke<TNode>(
        IReadOnlyList<JsonPathFunctionValue<TNode>> arguments,
        JsonPathEvaluationContext<TNode> context)
    {
        var isEven = arguments[0].AsValue().TryGetNumber(context.ValueVisitor, out var n) && n % 2 == 0;
        return JsonPathFunctionValue<TNode>.FromLogical(isEven);
    }
}

var options = new JsonPathOptions
{
    AllowFilterSelectors = true,
    Functions = JsonPathFunctionRegistry.Default.With(new IsEvenFunction()),
};

JsonPathQuery.Parse("$[?is_even(@.n)]", options);
```

`Invoke` is generic for the same reason `Apply` is: a function has to work against every JSON representation, so it reads values through the context's visitor rather than through any concrete JSON type. Names must match the RFC's `function-name` rule — lower-case ASCII, digits and underscores, starting with a letter — and a custom function is subject to exactly the same parse-time type checks as a built-in.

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

## Configuration

`JsonPathOptions` bundles every parse- and evaluation-time setting into one immutable object. `AllowFilterSelectors` and `Functions` are covered where they're relevant — [Filter selectors](#filter-selectors) and [Custom functions](#custom-functions) — the remaining options:

| Option | Default | |
| --- | --- | --- |
| `MaxFilterDepth` | `32` | Caps how deeply filter expressions may nest (`((((...))))`), guarding parsing against a query crafted to exhaust the stack (RFC 9535 §4.1). |
| `MaxRegexLength` | `1024` | The longest pattern `match()`/`search()` will compile. A pattern can come from the queried document rather than the query itself, so this isn't bounded by what you wrote. |
| `RegexTimeout` | 1 second | The time budget a single `match()`/`search()` evaluation gets. Mostly a backstop: patterns are compiled with `RegexOptions.NonBacktracking`, whose matching time is already linear in the input length. |
| `RegexCache` | `new RegexCache()` | Compiles and caches the patterns behind `match()`/`search()` — see [RegexCache](#regexcache) below. |

### RegexCache

Every distinct pattern `match()`/`search()` is asked to evaluate has to be validated against the I-Regexp grammar, translated and compiled before it can run — work worth skipping on repeat lookups of the same pattern. That's what `RegexCache` does, through the `IRegexCache` extension point:

```csharp
public interface IRegexCache
{
    Regex? GetOrCreate(string pattern, bool anchored, TimeSpan timeout);
}
```

`(pattern, anchored, timeout)` together form the cache key — `anchored` because `match()` and `search()` compile the same pattern differently, and `timeout` because it's baked into the compiled `Regex` itself.

The default implementation, `RegexCache`, is a bounded cache: it holds up to `Capacity` distinct patterns (128 by default) and simply stops adding new ones once full, rather than growing without limit or evicting anything. A pattern that arrives once the cache is full is still compiled and returned correctly — it's just compiled again on the next lookup instead of being remembered. That cap matters because a pattern can come from the *document* being queried (`match(@.text, @.pattern)`), not just the query, so an attacker controlling the document controls how many distinct patterns get thrown at the cache.

`JsonPathOptions.RegexCache` defaults to a fresh `new RegexCache()` per `JsonPathOptions` instance, so caches are naturally scoped to whichever options they're attached to and don't leak across unrelated queries or tests. To change that:

```csharp
// A bigger cache, still the default eviction policy:
var options = new JsonPathOptions { RegexCache = new RegexCache(capacity: 1000) };

// One cache shared across several JsonPathOptions instances, so compiled patterns are pooled:
var sharedCache = new RegexCache();
var a = new JsonPathOptions { RegexCache = sharedCache };
var b = new JsonPathOptions { RegexCache = sharedCache };
```

Implement `IRegexCache` yourself for a different eviction policy (LRU, time-based, ...), to scope a cache per tenant in a multi-tenant service, or to swap in a no-op cache for tests that don't want caching to affect what they're asserting.

## Limitations

- **JSON numbers are `double`.** Integers beyond 2<sup>53</sup> lose precision when *compared inside a filter*, so `9007199254740993 == 9007199254740992` is true. RFC 9535 §2.3.5.2.2 leaves the comparison of numbers outside the I-JSON interoperable range implementation-defined, so this is conforming — but it is worth knowing. Indices and slice bounds are exact across the full ±(2<sup>53</sup>−1) range the RFC requires.
- **I-Regexp character classes are not code-point aware.** `.` correctly matches a whole surrogate pair, but a class such as `[a-￿]` is matched over UTF-16 code units, so ranges that span the supplementary planes can behave unexpectedly.
- Evaluation is eager: each segment's results are fully materialized into a `List<TNode>` before the next segment runs; there is no streaming/pull-based evaluation.
- There is no evaluation-time budget. Parsing is bounded (`MaxFilterDepth`) and regular expressions are bounded (`MaxRegexLength`, `RegexTimeout`, non-backtracking matching), but a deeply nested filter over a very large document can still be expensive. If you evaluate untrusted queries against untrusted documents, impose your own timeout.
- Targets `net10.0` only — there's no multi-targeting down to older TFMs yet.

### Conformance

The full [JSONPath Compliance Test Suite](https://github.com/jsonpath-standard/jsonpath-compliance-test-suite) — 703 cases covering every selector, the filter grammar, the function extensions and normalized paths — runs as part of the test suite, with **no** skipped cases and an empty known-deviations list. The vendored copy lives in `src/JsonPath.UnitTests/Compliance/` under its own BSD-2-Clause licence.

## Architecture & extension points

A query is parsed into a small AST: `JsonPathQuery.Parse(path)` returns a `JsonPathQuery`, which is just an ordered list of `JsonPathSegment`s (`ChildSegment` or `DescendantSegment`), each carrying a list of `JsonPathSelector`s (`NameSelector`, `WildcardSelector`, `IndexSelector`, `SliceSelector`, `FilterSelector`). Both `JsonPathSegment` and `JsonPathSelector` expose an `Apply<TNode>` method that does the actual work of navigating one JSON node. `Apply` takes and returns `JsonPathMatch<TNode>` — a node paired with its [normalized path](#normalized-paths) — so that a selector, which is the only thing that knows *which* member or index it picked, is also the thing that extends the path by that step.

`Apply` also receives a `JsonPathEvaluationContext<TNode>`, which carries the visitor, the options in force, and the **root** of the document. The root is there because a filter may contain an absolute query (`$[?@.price < $.limit]`) that has to be resolved against the whole document rather than against the node being tested — information no individual selector would otherwise have.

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
    long GetArrayLength(TNode node);
    TNode GetArrayItem(TNode node, long index);
    IEnumerable<KeyValuePair<string, TNode>> GetObjectMembers(TNode node);
}
```

`JsonElementVisitor` and `JsonNodeVisitor` are the two built-in implementations — each is a small, self-contained adapter translating those five operations into the corresponding `JsonElement`/`JsonNode` API calls. This is the extension point: **JSONPath support for a new JSON representation (e.g. MongoDB's `BsonValue`, or a custom document model) is a matter of implementing `IJsonPathVisitor<TYourNodeType>`**, then evaluating with it directly:

```csharp
var query = JsonPathQuery.Parse("$..price");
var results = query.Evaluate(root, MyCustomVisitor.Instance);          // List<TYourNodeType>
var located = query.EvaluateWithPaths(root, MyCustomVisitor.Instance); // List<JsonPathMatch<TYourNodeType>>
```

Normalized paths come for free with a new visitor: they are derived entirely from the member names and indices the selectors traverse, so nothing about them is representation-specific.

Filters need one thing more. Navigating structure is enough to *find* nodes, but comparing them means reading their actual values, so a visitor opts into filter support by additionally implementing `IJsonPathValueVisitor<TNode>`:

```csharp
public interface IJsonPathValueVisitor<TNode> : IJsonPathVisitor<TNode>
{
    JsonPathValueKind GetValueKind(TNode node);   // String, Number, Boolean or Null
    string GetString(TNode node);
    double GetNumber(TNode node);
    bool GetBoolean(TNode node);
}
```

This is deliberately a second interface rather than four more members on the first: a visitor written before filters existed keeps working unchanged for every query that does not use one. Evaluating a query that *does* contain a filter with a visitor that only implements `IJsonPathVisitor<TNode>` throws a `NotSupportedException` naming the visitor, once, up front — rather than failing somewhere deep inside a comparison.

`JsonElementVisitor.cs` is the best starting point to copy from — it's the simplest of the two built-in visitors, since `JsonElement` has no notion of a distinguished `null` node the way `JsonNode?` does.

## License

[MIT](LICENSE)
