using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;

namespace AgentWars.Core.Views;

/// <summary>Decides what each viewer is shown of the battle in progress.</summary>
/// <remarks>
/// <para>Purpose: Inside a battle there is no fog, so a party sees every cell and sub-unit. A watcher whose seat sees the enclosing hex now (every watcher with fog off) sees it through its own fog (<see cref="BattleWatch"/>). A watcher who does not learns only the sides, the continents and the end, so that no hidden fact leaks.</para>
/// <para>When to use: By the host, for each client, after a battle starts, after each beat and when it ends.</para>
/// <para>Expected outcome: A view, a notice, or null when no battle is in progress. It changes no state.</para>
/// <para>Exceptions: An argument null exception when an argument is missing.</para>
/// </remarks>
public static class BattleViews
{
    /// <summary>Gives a viewer's sight of the battle in progress.</summary>
    /// <remarks>
    /// <para>Purpose: The one rule that the views, the playbacks and the strategic summary share.</para>
    /// <para>When to use: For a seat, or for an observer of every side, which passes null.</para>
    /// <para>Expected outcome: The view for a party, a viewer who sees the hex and an observer of every side, the notice for anyone else, and null when no battle is in progress.</para>
    /// <para>Exceptions: An argument null exception when the map or the state is missing.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="viewer">The seat, or null for an observer of every side.</param>
    public static BattleSight? For(GameMap map, MatchState state, SeatId? viewer)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        if (state.Battle is not { } battle)
        {
            return null;
        }

        if (Final(map, state, battle, viewer) is { } seen)
        {
            return new BattleSight(seen, null);
        }

        GameLog.Debug("{0} sees only the notice of battle {1}", viewer, battle.Id);
        return new BattleSight(null, Notice(map, battle, false));
    }

    /// <summary>Gives a viewer's view of a given battle, such as one that has just ended.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that cuts a battle's view to a viewer, for the battle in progress and for the battle as it stands after the beat that ended it.</para>
    /// <para>When to use: By <see cref="For"/>, and by the host when a battle ends and each viewer gets the units after the last beat.</para>
    /// <para>Expected outcome: The whole view for a party and an observer of every side, a view cut to the seat's fog for a watcher who sees the hex, and null for anyone else.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle, as it stands.</param>
    /// <param name="viewer">The seat, or null for an observer of every side.</param>
    public static BattleView? Final(GameMap map, MatchState state, Battle battle, SeatId? viewer)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        if (!Sees(map, state, battle, viewer))
        {
            return null;
        }

        BattleView whole = Build(map, state, battle);
        return Watches(battle, viewer) is { } seat ? BattleWatch.View(map, SeatPerspective.For(map, state, seat), whole) : whole;
    }

    /// <summary>Tells whether a viewer sees the battle itself.</summary>
    /// <remarks>
    /// <para>Purpose: A party always does, and so does an observer of every side. Any other seat does when it sees the enclosing hex now.</para>
    /// <para>When to use: By <see cref="For"/> and by the host when it decides who gets a beat's playback.</para>
    /// <para>Expected outcome: True when the viewer may see the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="viewer">The seat, or null for an observer of every side.</param>
    public static bool Sees(GameMap map, MatchState state, Battle battle, SeatId? viewer) =>
        viewer is not { } seat
        || battle.IsParty(Owner.Of(seat))
        || SeatPerspective.For(map, state, seat).Visible.Contains(battle.Hex);

    /// <summary>Gives a viewer's part of a beat's playback.</summary>
    /// <remarks>
    /// <para>Purpose: A party and an observer of every side get the whole playback, a watcher who sees the hex gets what its own fog shows, and anyone else gets none.</para>
    /// <para>When to use: When a beat's playback goes to the viewers of a battle, also after it ended.</para>
    /// <para>Expected outcome: The playback, a cut of it, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle the playback belongs to.</param>
    /// <param name="viewer">The seat, or null for an observer of every side.</param>
    /// <param name="playback">The whole playback, or null.</param>
    public static BeatPlayback? PlaybackFor(GameMap map, MatchState state, Battle battle, SeatId? viewer, BeatPlayback? playback)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        if (playback is null || !Sees(map, state, battle, viewer))
        {
            return null;
        }

        return Watches(battle, viewer) is { } seat ? BattleWatch.Playback(map, SeatPerspective.For(map, state, seat), playback) : playback;
    }

    /// <summary>Gives the seat of a viewer that watches a battle without fighting in it.</summary>
    /// <param name="battle">The battle.</param>
    /// <param name="viewer">The seat, or null for an observer of every side.</param>
    private static SeatId? Watches(Battle battle, SeatId? viewer) =>
        viewer is { } seat && !battle.IsParty(Owner.Of(seat)) ? seat : null;

    /// <summary>Gives the notice of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The sides and the continents are all that a watcher without sight may know, and the end.</para>
    /// <para>When to use: For a watcher without sight, and for the end of a battle.</para>
    /// <para>Expected outcome: The notice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="ended">Whether it has ended.</param>
    public static BattleNotice Notice(GameMap map, Battle battle, bool ended) =>
        new(battle.Parties.Lead, battle.Parties.Opposing, UnseenBattles.ForHex(map, battle.Hex), ended);

    /// <summary>Gives the strategic summary of the battle in progress for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The sides are public, and the hex goes only to a seat that sees it.</para>
    /// <para>When to use: By the match view's projection.</para>
    /// <para>Expected outcome: The summary, or null when no battle is in progress.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    public static ActiveBattle? Summary(GameMap map, MatchState state, SeatId seat) =>
        state.Battle is { } battle ? new ActiveBattle(battle.Parties.Lead, battle.Parties.Opposing, Sees(map, state, battle, seat) ? battle.Hex : null) : null;

    /// <summary>Builds the whole view of a battle.</summary>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle.</param>
    private static BattleView Build(GameMap map, MatchState state, Battle battle)
    {
        BattleContext context = BattleContext.Of(map, state, battle);
        ImmutableArray<BattleCellView> cells =
        [
            .. context.Area.Cells.Select(cell =>
            {
                context.Terrain.Lines.TryGetValue(cell, out Battles.Movement.TransportMasks? masks);
                return new BattleCellView(cell, context.Area.TryCode(cell) ?? string.Empty, context.Terrain.KindAt(cell), context.Area.IsCore(cell), masks?.Road ?? [], masks?.Rail ?? [])
                {
                    Seaport = battle.Seaports.Contains(cell),
                    Airport = battle.Airports.Contains(cell),
                    Urban = battle.Urban.Contains(cell),
                    Rubble = battle.Rubble.Contains(cell),
                    Fortified = battle.FortificationOwners.TryGetValue(cell, out Owner owner) ? owner : null,
                };
            }),
        ];
        ImmutableArray<BattleUnitView> units =
        [
            .. battle.SubUnits.Select(unit => new BattleUnitView(unit.Id.ToString(), unit.Owner, unit.Type, unit.Cell)
            {
                EmbarkedOn = unit.EmbarkedOn?.ToString(),
                IsMercenary = unit.IsMercenary,
                StepsLost = unit.StepsLost,
            }),
        ];
        return new BattleView(battle.Id.ToString(), battle.Hex, battle.StrategicTurn, battle.Beat, battle.Parties.Lead, battle.Parties.Opposing, battle.Parties.Shape, cells, units)
        {
            QuietBeatStreak = battle.QuietBeatStreak,
            EndReason = battle.EndReason,
        };
    }
}
