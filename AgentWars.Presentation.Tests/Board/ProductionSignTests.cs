using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests of how a production label's sign is split from its number.</summary>
/// <remarks>
/// <para>Purpose: A build panel draws the sign as its icon and the number as its text.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The number after the sign.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ProductionSignTests
{
    /// <summary>A label with the sign gives the rest, and any other label gives null.</summary>
    [Fact]
    public void TheNumberIsTheTextAfterTheSign()
    {
        Assert.Equal("14 / 5t", ProductionLabels.AfterSign(ProductionLabels.Sign + "14 / 5t"));
        Assert.Null(ProductionLabels.AfterSign("?"));
    }
}
