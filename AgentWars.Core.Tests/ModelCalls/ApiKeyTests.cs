using System.Text.Json;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Tests.ModelCalls;

/// <summary>Tests that a key never shows its text.</summary>
/// <remarks>
/// <para>Purpose: Guards the rule that a key stays in memory and out of every text.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ApiKeyTests
{
    /// <summary>A made-up key. It is fake and only for tests.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a text to search for.</para>
    /// <para>When to use: In every test of this class.</para>
    /// <para>Expected outcome: Never a real key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Fake = "test-key-not-real";

    /// <summary>Printing the key in any way gives the placeholder.</summary>
    /// <remarks>
    /// <para>Purpose: Covers ToString, interpolation and JSON.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No output holds the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PrintingDoesNotShowTheKey()
    {
        var key = new ApiKey(Fake);
        Assert.Equal("[API key]", key.ToString());
        Assert.DoesNotContain(Fake, $"{key}", StringComparison.Ordinal);
        Assert.DoesNotContain(Fake, JsonSerializer.Serialize(key), StringComparison.Ordinal);
        Assert.DoesNotContain(Fake, JsonSerializer.Serialize(new { key }), StringComparison.Ordinal);
    }

    /// <summary>Redact replaces every copy of the key.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the redaction.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both copies become the placeholder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RedactHidesTheKey()
    {
        var key = new ApiKey($"  {Fake} ");
        Assert.Equal("a [API key] b [API key]", key.Redact($"a {Fake} b {Fake}"));
    }

    /// <summary>A bad key throws without quoting its text.</summary>
    /// <remarks>
    /// <para>Purpose: Checks validation.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An argument exception with no key text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("secret-keyé")]
    [InlineData("secret key\nline")]
    public void ABadKeyIsRejectedWithoutQuotingIt(string text)
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => new ApiKey(text));
        Assert.DoesNotContain("secret", error.ToString(), StringComparison.Ordinal);
    }

    /// <summary>Keys with the same text are equal, and others are not.</summary>
    /// <remarks>
    /// <para>Purpose: Checks equality for use as a dictionary key.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal and unequal as the text says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EqualityFollowsTheText()
    {
        Assert.Equal(new ApiKey(Fake), new ApiKey(Fake));
        Assert.Equal(new ApiKey(Fake).GetHashCode(), new ApiKey($" {Fake}").GetHashCode());
        Assert.NotEqual(new ApiKey(Fake), new ApiKey("test-key-other"));
        Assert.NotEqual(new ApiKey(Fake), new ApiKey(Fake.ToUpperInvariant()));
    }
}
