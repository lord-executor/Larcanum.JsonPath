# Coding Style Guide (C#)

Most of the coding style rules used by a project are configured in the project's `.editorconfig` file. Not all rules can be expressed there, however, and some conventions require additional explanation.

In general, we follow the [Microsoft Naming Guidelines](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/naming-guidelines). Where Microsoft's naming guidelines are unspecified (for example, private and local variables), we follow the [.NET runtime Coding Style](https://github.com/dotnet/runtime/blob/HEAD/docs/coding-guidelines/coding-style.md).

We also use the `dotnet format` tool ([documentation](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-format)) to check for violations and apply automatic fixes.


## General

- Avoid `this` unless it is necessary to disambiguate a member access or otherwise improves clarity.
- Use `nameof(...)` instead of string literals containing member names whenever possible.
- Prefer C# language keywords for type references over their framework type names. For example, use `string` rather than `String`, and `int` rather than `Int32`.
- When calling static members, use the corresponding C# keyword where one exists. For example, use `string.Empty`, `string.Join(...)`, and `int.Parse(...)` rather than `String.Empty`, `String.Join(...)`, and `Int32.Parse(...)`.


## Naming Guidelines

- Use `PascalCase` for namespaces, classes, structs, records, interfaces, properties, and similar members.
- Use `camelCase` for parameters and local variables.
- Use `_camelCase` for private and internal fields.

## Accessibility Modifiers

Always specify the accessibility of members, even when it is the default (for example, `private string _foo` rather than `string _foo`). Interface members are the exception because they are necessarily public by design.

```ini
dotnet_style_require_accessibility_modifiers = for_non_interface_members:warning
```

## Code Blocks

- Use [Allman-style braces](https://en.wikipedia.org/wiki/Indentation_style#Allman_style).
- Always use braces, even for single-line conditionals.
- Opening braces must be on a new line and must not be indented relative to their parent.

```ini
csharp_prefer_braces = true:error
csharp_new_line_before_open_brace = all
csharp_indent_braces = false
```

## Async Methods

- We do **NOT** add the "...Async" suffix to _method names_ unless there is a very good reason to.
    - The convention of the "...Async" suffix was introduced to differentiate between synchronous and asynchronous variants of the same API, but in general when we have an asynchronous method there is no synchronous equivalent, so the suffix is not necessary.
    - Changing a method from synchronous to asynchronous does not change _what_*_ the method does and so it should not come with the additional baggage of a change in the method name. There are already plenty of other ways how a sync/async change is making itself known.
- While descriptive names are usually preferred, the parameter `CancellationToken cancellationToken = default` is just a bit too much and just ends up polluting otherwise readable code, so instead we call the parameter "ct" as in `CancellationToken ct = default`.

## Prefer Explicit Constructors over Primary Constructors

For classes, we always want to use explicit constructors over primary construcotrs.

For records, this is more a preference than a general rule and depends on the context. While primary constructors _can_ improve readability in some situations, that does not make up for the fact that once the code grows more complex, they tend to make things more confusing. Primary constructors really only make sense for very simple types that are not likely to change / grow beyond their initial design.

However, we do not modify existing code just to refactor primary constructors into explicit constructors. When the decision for a primary constructor is made explicitly, then there is usually a good reason for that.

## Record Types

We generally prefer `class` over `record` in most situations becuase of the situational limitations of records. While `record` types are a useful addition to the language and certainly have their use cases, they also have some rather subtle and dangerous problems. Some of those problems are

- Private fields in records have some rather surprising behaviors. From the [documentation](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/types/records#value-equality): "For records, value equality means that two variables of a record type are equal if the types match and all property **and field** values compare equal."
- Nondestructive mutation using the `with` operator does **NOT** call the constructor of the record which makes it very difficult to maintain internal state.
- Collection type properties are compared _by reference_ with the default equality implementation.

As a consequence of these problems, we consider the following guidelines with regards to the use of record types:

- Only use `record` and `record struct` if there is a really good reason, like the need for value equality or non-destructive mutation.
    - Using the primary constructor with automatic properties _can_ also be a reason since it can enhance the readability of the code. This should be limited to simple data-carrying types though and should be used carefully because of the issue with collection type properties.
        - Simple aggregation types for returning multiple values or passing multiple values as arguments.
        - Nested inner records for utility types
- Do **NOT** use record types in the following situations
    - For UI view models
    - For database entities - at least not for top level documents
    - For settings loaded from the `ConfigurationManger` since they commonly contain collections and sometimes have to be mutable

## Attributes

- Attributes should always be on a separate line before the declaration that they are applied to

```csharp
// good
[BsonRepresentation(BsonType.String)]
public EventState State { get; set; }

// bad
[BsonRepresentation(BsonType.String)] public EventState State { get; set; }
```

- Each attribute should be in its own set of square brackets "[" and "]". No combining of multiple attributes into one.

```csharp
// good
[Parameter]
[EditorRequired]
public string Name { get; set; } = default!;

// bad
[Parameter, EditorRequired]
public string Name { get; set; } = default!;
```

> [!Warning]
> It is not possible to configure this with the .editorconfig file nor is it possible to configure in Visual Studio. However, it is possible to configure this in Rider with the settings in "Settings" > "Editor" > "Code Style" > "C#" > "Line Breaks and Wrapping".

## Collection Initialization

- When initializing collections with collection expression support, then we prefer using [collection expressions](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/collection-expressions) over other forms of initialization.
    - e.g. `private IEnumerable<string> _names = [];`
    - Collection expressions were introduced in C# 12 / .NET 8 and make collection initialization more readable. Using them also provides an opportunity for future .NET optimizations.
    - This does not (yet) work for dictionaries _unless they are EMPTY_ or assignment to `var` variables.
- For dictionary initialization, we prefer the square-brackets-key-equals style of initialization
    
    ```csharp
    var myDict = new Dictionary<string, int>
    {
    		["first"] = 1,
    		["second"] = 42
    };
    ```

## Code Comments

- Avoid delimited comments (`/* ... */`) and prefer single-line comments (`//`).
- Wherever XML documentation is supported, prefer it over classic `//` comments.
  - Remove automatically generated `<param>` and `<returns>` elements when they are not needed. If one parameter is documented with `<param>`, document all parameters.
  - Use `<paramref>` when referring to a parameter naturally within a summary.
  - Use `<typeparamref>` when referring to a type parameter naturally within a summary of a method or class.
  - See the [C# documentation comment specification](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/documentation-comments) for further guidance.
- When documenting methods that implement an interface, put the documentation on the interface member itself where possible.
  - An implementation without its own documentation can inherit the interface documentation. If additional implementation-specific documentation is needed, use `<inheritdoc />` and extend it with the additional information.
