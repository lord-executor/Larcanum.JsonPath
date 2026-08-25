using AwesomeAssertions;
using AwesomeAssertions.Collections;

namespace Larcanum.JsonPath.UnitTests;

/// <summary>
/// Assertion helpers shared across the test suite.
/// </summary>
internal static class EquivalencyAssertionExtensions
{
    /// <summary>
    /// Behaves like <c>BeEquivalentTo</c>, but compares members using the runtime type of each object
    /// instead of its declared type.
    /// </summary>
    /// <remarks>
    /// The default declared-typing behavior reflects on <typeparamref name="T"/> itself, not the concrete
    /// type of each element. For collections of <see cref="JsonPathSegment"/> or <see cref="JsonPathSelector"/>,
    /// that means only the members declared on those abstract base classes get compared, silently ignoring
    /// derived-class properties like <see cref="NameSelector.Name"/> or <see cref="IndexSelector.Index"/>.
    /// </remarks>
    public static AndConstraint<GenericCollectionAssertions<T>> BeEquivalentToRuntimeTyped<T, TExpectation>(
        this GenericCollectionAssertions<T> assertions,
        IEnumerable<TExpectation> expectation,
        string because = "",
        params object[] becauseArgs)
    {
        return assertions.BeEquivalentTo(expectation, options => options.PreferringRuntimeMemberTypes(), because, becauseArgs);
    }
}
