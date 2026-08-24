The initial goal of this project is to create a relatively simple JSONPath parser and processor that works with `System.Text.Json` and **both** of its surprisingly heterogeneous representations in the form of `JsonElement` and `JsonNode` and its derived types. `JsonElement` is the immutable representation of JSON meant for _parsing_ JSON strings and `JsonNode` is essentially the DOM representation for JSON meant for _building_ JSON documents. In the end, however, in both cases, we expect to be able to use JSONPath to access the structure. The `Larcanum.JsonPath` APIs should provide a _unified_ way to access JSON values.

The syntax and semantics of JSONPath are defined in [RFC 9535](https://datatracker.ietf.org/doc/html/rfc9535), but for this first version, we want to keep things simple and completely **ignore** the _filter selectors_ and the _function extensions_ part of the specification.

Architecturally, we want to parse JSONPath expressions into something akin to an AST (abstract syntax tree) representation, except that it is of course a degenerate tree which is just a _list_ of _segments_. On top of that, we use a _visitor pattern_ with different implementations for `JsonElement` and `JsonNode` with the explicit goal that eventually, we can also add visitor implementations for other JSON representations like MongoDB BSON.

For convenient integration of the API, we make use of extension blocks to provide simple extension methods like these:

```cs
var json = """
[
    {"foo": 42, "bar": "Hello"},
    {"foo": 666 },
    {"bar": "World", "baz": true},
]
""";

var element = JsonSerializer.Deserialize<JsonElement>(json);

element.Get<long>("$[0].foo"); // 42 - fails if there are 0 or more than 1 nodes in the result set
element.GetFirst<string>("$..bar"); // "Hello" - returns a default value if there is no match
element.GetAll("$[0,1]"); // IEnumerable<JsonElement> with the first two array elements
```

Study the RFC carefully to ensure that the implementation is compliant with what the specification says and create unit tests to verify this behavior.
