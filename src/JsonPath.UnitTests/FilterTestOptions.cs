namespace Larcanum.JsonPath.UnitTests;

/// <summary>
/// Shared parse options for the filter tests.
/// </summary>
/// <remarks>
/// Filters are enabled per parse rather than by assigning <see cref="JsonPathOptions.Default"/>, because that
/// static is shared with every other test running in parallel.
/// </remarks>
internal static class FilterTestOptions
{
    public static readonly JsonPathOptions Enabled = new() { AllowFilterSelectors = true };
}
