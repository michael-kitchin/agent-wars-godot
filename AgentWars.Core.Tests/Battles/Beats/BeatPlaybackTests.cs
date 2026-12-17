using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>The contract cases of the kill edges that a battle's turn update shows, and of the path clip.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's two kill slice cases, which leave the air strike victims out and include the melee ones, and covers the clip of a march path.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BeatPlaybackTests
{
    /// <summary>Makes a kill edge with a number for the victim and the killer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: An edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="victim">The victim's number.</param>
    /// <param name="killer">The killer's number.</param>
    private static BattleKill Kill(int victim, int killer) => new(Sub(victim), [Sub(killer)]);

    /// <summary>Makes a sub-unit ID from a number.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each edge its own sub-units.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: An ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The number.</param>
    private static SubUnitId Sub(int number) => new(new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Infantry, number), 1);

    /// <summary>The turn update leaves out air strike victims.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case with direct fire, air strike and return fire edges.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Two edges, the ranged and the return fire victim.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTurnUpdateOmitsAirStrikeVictims()
    {
        var playback = new BeatPlayback { KillsByDirectFire = [Kill(1, 11)], KillsByAirStrike = [Kill(2, 12)], KillsByReturnFire = [Kill(3, 13)] };

        ImmutableArray<BattleKill> edges = playback.KillEdgesForTurnUpdate;

        Assert.Equal([Sub(1), Sub(3)], edges.Select(edge => edge.Victim));
    }

    /// <summary>The turn update includes melee kills.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case with direct fire, melee and air strike edges.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Two edges, the ranged and the melee victim.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTurnUpdateIncludesMeleeEdges()
    {
        var playback = new BeatPlayback { KillsByDirectFire = [Kill(1, 11)], KillsByMelee = [Kill(2, 12)], KillsByAirStrike = [Kill(3, 13)] };

        Assert.Equal([Sub(1), Sub(2)], playback.KillEdgesForTurnUpdate.Select(edge => edge.Victim));
    }

    /// <summary>A march path is cut at the stop, and dropped when it does not reach it.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the clip of the path prefix to the cell where the sub-unit stopped.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The prefix to the stop, the whole path when it ends there, and none otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchPathIsCutAtTheStop()
    {
        HexCell[] ring = [.. HexGrid.Disk(HexCell.Parse("8496ab5ffffffff"), 1).Take(4)];
        ImmutableArray<HexCell> path = [.. ring];

        Assert.Equal(ring[..3], BeatPlayback.Clip(ring[2], path));
        Assert.Equal(ring, BeatPlayback.Clip(ring[3], path));
        Assert.Null(BeatPlayback.Clip(ring[0], path));
        Assert.Null(BeatPlayback.Clip(HexCell.Parse("8496ab5ffffffff"), [ring[0]]));
    }
}
