using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Players;

/// <summary>Works out whether a seat is told about a battle that others fight.</summary>
/// <remarks>
/// <para>Purpose: While one player fights, the others wait. Each of them reads who fights and, when their own sight covers the hex, may watch.</para>
/// <para>When to use: Each frame by the waiting strip, with the match view of the seat.</para>
/// <para>Expected outcome: Null for a party, for an observer of an AI-only match, when no battle is on, and while the battle is already on screen. Otherwise the sides and whether Watch is offered.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleBannerFacts
{
    /// <summary>Makes the banner's input.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the rule in one tested place.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: See the class.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the map or the view is missing.</para>
    /// </remarks>
    /// <param name="map">The map, for the side names.</param>
    /// <param name="world">The seat's strategic view.</param>
    /// <param name="viewer">The seat, or null for an observer.</param>
    /// <param name="onScreen">Whether the battle is already on screen.</param>
    /// <param name="continent">The battle's continent as the notice named it, or null.</param>
    public static BannerBattleInput? Of(GameMap map, MatchView world, SeatId? viewer, bool onScreen, string? continent)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(world);
        if (world.ActiveBattle is not { } battle || viewer is not { } seat || onScreen)
        {
            return null;
        }

        if (battle.Lead.Seat == seat || battle.Opposing.Seat == seat)
        {
            return null;
        }

        return new BannerBattleInput([SideNames.Of(map, world, battle.Lead), SideNames.Of(map, world, battle.Opposing)], continent, world.TurnNumber, battle.Hex is not null);
    }
}
