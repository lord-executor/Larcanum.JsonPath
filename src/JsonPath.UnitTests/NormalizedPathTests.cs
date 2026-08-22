using AwesomeAssertions;

namespace Larcanum.JsonPath.UnitTests;

public class NormalizedPathTests
{
    [Test]
    public void ToString_Root_ReturnsRootIdentifier()
    {
        var path = NormalizedPath.Root;

        path.ToString().Should().Be("$");
    }

    [Test]
    public void ToString_NameStep_UsesSingleQuotedBracketNotation()
    {
        var path = NormalizedPath.Root.Append("a");

        path.ToString().Should().Be("$['a']");
    }

    [Test]
    public void ToString_IndexStep_UsesBareIndexInBrackets()
    {
        var path = NormalizedPath.Root.Append(2);

        path.ToString().Should().Be("$[2]");
    }

    [Test]
    public void ToString_MixedSteps_RendersStepsInOrderFromTheRoot()
    {
        var path = NormalizedPath.Root.Append("store").Append("book").Append(0).Append("author");

        path.ToString().Should().Be("$['store']['book'][0]['author']");
    }

    [Test]
    public void Append_DoesNotModifyThePathItWasCalledOn()
    {
        var path = NormalizedPath.Root.Append("a");

        var child = path.Append("b");

        path.ToString().Should().Be("$['a']");
        child.ToString().Should().Be("$['a']['b']");
    }

    // The normal-escapable rule of RFC 9535 Section 2.7.
    [Test]
    [Arguments('\b', "$['\\b']")]
    [Arguments('\f', "$['\\f']")]
    [Arguments('\n', "$['\\n']")]
    [Arguments('\r', "$['\\r']")]
    [Arguments('\t', "$['\\t']")]
    [Arguments('\'', "$['\\'']")]
    [Arguments('\\', "$['\\\\']")]
    public void ToString_NameWithShorthandEscapableCharacter_UsesTheShorthandEscape(char c, string expected)
    {
        var path = NormalizedPath.Root.Append(c.ToString());

        path.ToString().Should().Be(expected);
    }

    // The normal-hexchar rule of RFC 9535 Section 2.7 covers exactly those control characters that have no
    // shorthand escape, always as four hex digits with the letters in lower case.
    [Test]
    [Arguments(0x00, "$['\\u0000']")]
    [Arguments(0x01, "$['\\u0001']")]
    [Arguments(0x07, "$['\\u0007']")]
    [Arguments(0x0b, "$['\\u000b']")]
    [Arguments(0x0e, "$['\\u000e']")]
    [Arguments(0x0f, "$['\\u000f']")]
    [Arguments(0x1f, "$['\\u001f']")]
    public void ToString_NameWithControlCharacterWithoutShorthandEscape_UsesLowerCaseHexEscape(int codePoint, string expected)
    {
        var path = NormalizedPath.Root.Append(((char)codePoint).ToString());

        path.ToString().Should().Be(expected);
    }

    // normal-unescaped omits only the control characters, the apostrophe, and the reverse solidus, so
    // everything else - notably the double quote and the solidus, which the string grammar of Section 2.3.1
    // does allow to be escaped - stays verbatim.
    [Test]
    [Arguments("\"", "$['\"']")]
    [Arguments("/", "$['/']")]
    [Arguments("j j", "$['j j']")]
    [Arguments("k.k", "$['k.k']")]
    [Arguments("é", "$['é']")]
    [Arguments("☺", "$['☺']")]
    [Arguments("\U0001F600", "$['\U0001F600']")]
    public void ToString_NameWithCharacterThatMustNotBeEscaped_EmitsItVerbatim(string name, string expected)
    {
        var path = NormalizedPath.Root.Append(name);

        path.ToString().Should().Be(expected);
    }

    [Test]
    public void ToString_DeeplyNestedPath_DoesNotOverflowTheStack()
    {
        var path = Enumerable.Range(0, 100_000).Aggregate(NormalizedPath.Root, (current, i) => current.Append(i));

        path.ToString().Should().StartWith("$[0][1][2]").And.EndWith("[99999]");
    }

    [Test]
    public void Append_NegativeIndex_ThrowsArgumentOutOfRangeException()
    {
        var act = () => NormalizedPath.Root.Append(-1);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Test]
    public void Equals_PathsBuiltFromTheSameSteps_AreEqual()
    {
        var left = NormalizedPath.Root.Append("a").Append(0);
        var right = NormalizedPath.Root.Append("a").Append(0);

        left.Equals(right).Should().BeTrue();
        (left == right).Should().BeTrue();
        left.GetHashCode().Should().Be(right.GetHashCode());
    }

    [Test]
    public void Equals_PathsWithDifferentSteps_AreNotEqual()
    {
        var left = NormalizedPath.Root.Append("a").Append(0);
        var right = NormalizedPath.Root.Append("a").Append(1);

        left.Equals(right).Should().BeFalse();
        (left != right).Should().BeTrue();
    }

    [Test]
    public void Equals_NameStepAndIndexStepThatRenderDifferently_AreNotEqual()
    {
        var name = NormalizedPath.Root.Append("0");
        var index = NormalizedPath.Root.Append(0);

        name.Equals(index).Should().BeFalse();
    }

    [Test]
    public void Equals_Null_ReturnsFalse()
    {
        var path = NormalizedPath.Root.Append("a");

        path.Equals(null).Should().BeFalse();
        (path == null).Should().BeFalse();
    }
}
