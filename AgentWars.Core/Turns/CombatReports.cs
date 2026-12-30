using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Turns;

/// <summary>Works out what each seat may know about the fights of a turn.</summary>
/// <remarks>
/// <para>Purpose: Holds the visibility rules in one place. A seat sees a hex when it is visible before or after the turn. With fog off, every hex is. A loss the seat caused is not enough: return fire can hit an attacker in a hex out of sight, and the infantry of a drop that was shot down is recorded at its base. Only a missile strike tells its launcher what it destroyed in a hex it cannot see.</para>
/// <para>When to use: By the turn, once for each seat.</para>
/// <para>Expected outcome: A <see cref="CombatReport"/> with only the rows the seat may know, and never a unit ID or hex of a hidden attacker.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CombatReports
{
    /// <summary>Builds the report of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rules. A seat that is knocked out this turn still gets this turn's report.</para>
    /// <para>When to use: Once for each seat, after the turn is resolved.</para>
    /// <para>Expected outcome: The report.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="ledger">The ledger of the turn's combat.</param>
    /// <param name="fortifications">The fortification losses of the turn.</param>
    /// <param name="before">The match when the turn began.</param>
    /// <param name="after">The match after the turn.</param>
    /// <param name="seat">The seat.</param>
    public static CombatReport For(GameMap map, CombatLedger ledger, IReadOnlyList<FortificationReport> fortifications, MatchState before, MatchState after, SeatId seat)
    {
        GameLog.Debug("Building the combat report of {0}", seat);
        Owner owner = Owner.Of(seat);
        SeatPerspective seenBefore = SeatPerspective.For(map, before, seat);
        SeatPerspective seenAfter = SeatPerspective.For(map, after, seat);
        bool Sees(HexCell cell) => seenBefore.Visible.Contains(cell) || seenAfter.Visible.Contains(cell);
        HashSet<HexCell> fought = FoughtCells(ledger, before, after, owner);
        HashSet<HexCell> launchedAt = [.. ledger.Launches.Where(launch => launch.Owner == owner).Select(launch => launch.Target)];
        bool Knows(HexCell cell, Owner? by, LossCause cause) => fought.Contains(cell) || Sees(cell) || (by == owner && cause is LossCause.Missile or LossCause.CarrierLost && launchedAt.Contains(cell));
        return new CombatReport
        {
            OwnLosses = [.. ledger.Losses.Where(loss => loss.Owner == owner)],
            EnemyLosses = [.. ledger.Losses.Where(loss => loss.Owner != owner && Knows(loss.Cell, loss.By, loss.Cause))],
            OwnDamage = [.. ledger.Damage.Where(row => row.Owner == owner)],
            EnemyDamage = [.. ledger.Damage.Where(row => row.Owner != owner && Knows(row.Cell, row.By, row.Cause))],
            Infrastructure = [.. ledger.InfrastructureLosses.Where(loss => loss.By == owner || before.Control.GetValueOrDefault(loss.Cell) == owner || Sees(loss.Cell))],
            MissileStrikes =
            [
                .. ledger.Launches.Where(launch => launch.Owner == owner || launch.TargetController == owner || before.Control.GetValueOrDefault(launch.Target) == owner || Sees(launch.Target)).Select(launch => launch.Owner == owner
                    ? new MissileStrikeReport(launch.Owner, launch.Target, launch.UrbanDestroyed, launch.AirportsDestroyed, launch.SeaportsDestroyed, launch.FortificationsDestroyed, launch.Unit, launch.From)
                    : new MissileStrikeReport(launch.Owner, launch.Target, launch.UrbanDestroyed, launch.AirportsDestroyed, launch.SeaportsDestroyed, launch.FortificationsDestroyed)),
            ],
            Fortifications = [.. fortifications.Where(row => row.Owner == owner || before.Control.GetValueOrDefault(row.Cell) == owner || seenAfter.KnowsFortifications(row.Cell) || seenBefore.KnowsFortifications(row.Cell))],
            Ferries = [.. ledger.Ferries.Where(ferry => ferry.Owner == owner).Select(ferry => new FerryReport(ferry.Unit, ferry.From, ferry.To, ferry.Path))],
            AirDrops = [.. ledger.Drops.Where(drop => drop.Owner == owner).Select(drop => new AirDropReport(drop.Unit, drop.From, drop.Target, drop.ReturnsToBase, drop.Infantry))],
            HeadOnHeld = [.. ledger.HeadOnContacts.SelectMany(contact => contact.Holding).Where(unit => before.Units.Any(candidate => candidate.Id == unit && candidate.Owner == owner)).OrderBy(unit => unit.ToString(), StringComparer.Ordinal)],
        };
    }

    /// <summary>Lists the hexes where an owner fought: its units stood there, before or after the turn, or it lost a unit there.</summary>
    /// <remarks>
    /// <para>Purpose: A seat knows what happened in a hex where it fought, whatever fog hides. The combat report and the playback use this one rule.</para>
    /// <para>When to use: By <see cref="For"/> and by the playback builder.</para>
    /// <para>Expected outcome: A new set of hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="before">The state before the turn.</param>
    /// <param name="after">The state after the turn.</param>
    /// <param name="owner">The owner.</param>
    internal static HashSet<HexCell> FoughtCells(CombatLedger ledger, MatchState before, MatchState after, Owner owner) =>
        [.. before.Units.Where(unit => unit.Owner == owner).Select(unit => unit.Cell), .. after.Units.Where(unit => unit.Owner == owner).Select(unit => unit.Cell), .. ledger.Losses.Where(loss => loss.Owner == owner).Select(loss => loss.Cell)];
}
