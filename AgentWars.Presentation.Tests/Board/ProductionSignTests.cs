using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests of how a production label's sign is split from its number and placed beside it.</summary>
/// <remarks>
/// <para>Purpose: The map draws the sign and the number as two texts, centered together on the hex.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The number after the sign, and the two parts side by side around the middle.</para>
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

    /// <summary>The sign stands left of the number with no gap, and the pair is centered.</summary>
    [Fact]
    public void TheSignAndTheNumberAreCenteredTogether()
    {
        (double sign, double number) = ProductionLabels.Centers(10.0, 30.0);

        double signWidth = 10.0 * ProductionLabels.SignShare;
        Assert.Equal(-(signWidth + 30.0) / 2.0, sign - (signWidth / 2.0), 9);
        Assert.Equal(sign + (signWidth / 2.0), number - 15.0, 9);
        Assert.Equal((signWidth + 30.0) / 2.0, number + 15.0, 9);
    }

    /// <summary>A label is one and a half times the hex text, 15 px on a hex of 10 px text, at the owner's request.</summary>
    [Fact]
    public void ALabelIsOneAndAHalfTimesTheHexText() => Assert.Equal(1.5, HexOverlay.LabelScale);
}
