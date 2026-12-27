using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Playback;
using Xunit;

namespace AgentWars.Presentation.Tests.Orders;

/// <summary>Checks the widths of the order lines.</summary>
/// <remarks>
/// <para>Purpose: Attack lines are a quarter wider than movement lines.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The widths of each stroke and playback kind.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OrderLineWidthsTests
{
    /// <summary>The attack strokes and playback kinds are 1.25 times the movement widths, field by field.</summary>
    [Fact]
    public void AttackLinesAreAQuarterWider()
    {
        OrderLineWidths[] attacks =
        [
            OrderLineWidths.For(OrderLineStyle.AttackSolid),
            OrderLineWidths.For(OrderLineStyle.AttackDashed),
            OrderLineWidths.For(OrderLineStyle.AttackDotted),
            .. Enum.GetValues<PlaybackLineKind>().Select(OrderLineWidths.For),
        ];
        OrderLineWidths movement = OrderLineWidths.Movement;
        foreach (OrderLineWidths widths in attacks)
        {
            Assert.Equal(movement.CoreHalf * 1.25, widths.CoreHalf, 9);
            Assert.Equal(movement.CasingHalf * 1.25, widths.CasingHalf, 9);
            Assert.Equal(movement.ArrowLength * 1.25, widths.ArrowLength, 9);
            Assert.Equal(movement.ArrowHalf * 1.25, widths.ArrowHalf, 9);
        }

        Assert.Equal(0.28125, OrderLineWidths.Attack.CoreHalf);
        Assert.Equal(0.5, OrderLineWidths.Attack.CasingHalf);
    }

    /// <summary>Both movement strokes keep the movement widths.</summary>
    [Fact]
    public void MovementStrokesKeepTheirWidth()
    {
        Assert.Equal(OrderLineWidths.Movement, OrderLineWidths.For(OrderLineStyle.MovementSolid));
        Assert.Equal(OrderLineWidths.Movement, OrderLineWidths.For(OrderLineStyle.MovementDashed));
    }
}
