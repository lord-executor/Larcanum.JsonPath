using Larcanum.JsonPath.Functions;

namespace Larcanum.JsonPath;

/// <summary>
/// Controls which parts of the JSONPath grammar <see cref="JsonPathQuery.Parse(string, JsonPathOptions)"/>
/// accepts, and the resource limits applied while a query is parsed and evaluated.
/// </summary>
/// <remarks>
/// Instances are immutable, so <see cref="Default"/> is replaced rather than mutated in place. That keeps a
/// concurrent parse from observing a half-updated configuration.
/// </remarks>
public sealed class JsonPathOptions
{
    /// <summary>
    /// The options used by the overloads that do not take one, most notably
    /// <see cref="JsonPathQuery.Parse(string)"/> and the <c>Get</c>/<c>GetAll</c> extension methods.
    /// </summary>
    /// <remarks>
    /// Filter selectors are enabled process-wide with a single assignment:
    /// <code>
    /// JsonPathOptions.Default = new JsonPathOptions { AllowFilterSelectors = true };
    /// </code>
    /// </remarks>
    public static JsonPathOptions Default { get; set; } = new();

    /// <summary>
    /// Whether filter selectors (<c>$[?@.price &lt; 10]</c>) and the function extensions they contain may be
    /// parsed. Defaults to <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// Filter expressions are a small language of their own and broaden the attack surface of a query
    /// considerably (RFC 9535 Section 4), so they have to be opted into rather than opted out of. A filter
    /// selector in a query parsed with this disabled is rejected with a <see cref="JsonPathParseException"/>.
    /// </remarks>
    public bool AllowFilterSelectors { get; init; }

    /// <summary>
    /// The maximum nesting depth of filter expressions. Guards against a query crafted to exhaust the stack
    /// while parsing (RFC 9535 Section 4.1). Defaults to 32.
    /// </summary>
    public int MaxFilterDepth { get; init; } = 32;

    /// <summary>
    /// The maximum length, in characters, of a regular expression passed to <c>match()</c> or <c>search()</c>.
    /// Patterns can originate from the queried document, so their size is not bounded by the query. Defaults to 1024.
    /// </summary>
    public int MaxRegexLength { get; init; } = 1024;

    /// <summary>
    /// The time a single <c>match()</c> or <c>search()</c> evaluation may take. Defaults to one second.
    /// </summary>
    public TimeSpan RegexTimeout { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Compiles and caches the patterns <c>match()</c> and <c>search()</c> use. Defaults to a new
    /// <see cref="Functions.RegexCache"/>.
    /// </summary>
    /// <remarks>
    /// The default cache is process-wide only if the same <see cref="JsonPathOptions"/> instance is reused;
    /// each <c>new JsonPathOptions()</c> gets its own. Supply a shared instance to pool compiled patterns
    /// across options, or a custom <see cref="IRegexCache"/> to change the eviction policy or scope the cache
    /// per tenant.
    /// </remarks>
    public IRegexCache RegexCache { get; init; } = new RegexCache();

    /// <summary>
    /// The function extensions a query may call. Defaults to
    /// <see cref="JsonPathFunctionRegistry.Default"/>, which holds the five functions defined by the RFC.
    /// </summary>
    /// <remarks>
    /// Custom functions are added by handing over an extended registry:
    /// <code>
    /// var options = new JsonPathOptions
    /// {
    ///     AllowFilterSelectors = true,
    ///     Functions = JsonPathFunctionRegistry.Default.With(new MyFunction()),
    /// };
    /// </code>
    /// </remarks>
    public JsonPathFunctionRegistry Functions { get; init; } = JsonPathFunctionRegistry.Default;
}
