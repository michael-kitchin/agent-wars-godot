using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Consultations;
using AgentWars.Core.Orders;
using AgentWars.Core.Replies;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Tests of the activity-log line that ends a consultation.</summary>
/// <remarks>
/// <para>Purpose: A battle's consultation counts its beat's orders, in the reference's battle wording, and a turn's keeps its own.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The battle line ends its counts with embarks, and the turn line with missile launches.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultSummaryLineTests
{
    /// <summary>Makes an outcome with no orders, for a turn or a beat.</summary>
    /// <param name="beat">The beat's orders, or null for a turn's reply.</param>
    private static ReplyOutcome Outcome(BeatOrders? beat) => new()
    {
        Orders = OrderSet.Empty,
        Strategy = string.Empty,
        Propaganda = string.Empty,
        DropReasons = [],
        HeldReasons = [],
        ConvertedToMarch = [],
        AttackPicks = [],
        StoredSubscriptions = 0,
        BattleOrders = beat,
    };

    /// <summary>A beat's line counts its embarks, and a turn's its missile launches.</summary>
    /// <remarks>
    /// <para>Purpose: The battle line used to count the turn's orders, which a battle reply leaves empty.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's two wordings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABeatsLineCountsItsOwnOrdersInTheBattleWording()
    {
        string beat = ConsultSummaryLine.Planned(Outcome(BeatOrders.None), TimeSpan.FromMilliseconds(12), new ConsultUsage());
        string turn = ConsultSummaryLine.Planned(Outcome(null), TimeSpan.FromMilliseconds(12), new ConsultUsage());

        Assert.Equal("AI planning complete in 12 ms: 0 movement, 0 ranged, 0 air strike(s), 0 ferry, 0 embark.", beat);
        Assert.Equal("AI planning complete in 12 ms: 0 movement, 0 ranged, 0 air strike(s), 0 ferry, 0 missile launch(es).", turn);
    }
}
