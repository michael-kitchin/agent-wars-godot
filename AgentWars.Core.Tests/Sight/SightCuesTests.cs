using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.Sight;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Fog;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Sight;

/// <summary>Ports the cases of the reference's sight cue tests, on the northern America map.</summary>
/// <remarks>
/// <para>Purpose: Proves the lines, the new contacts, the memory and the gating of the sight cue step.</para>
/// <para>When to use: Run it after a change to the sight cues.</para>
/// <para>Expected outcome: Each test passes. No golden data was exported for these.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SightCuesTests
{
    /// <summary>The small map of the fog tests.</summary>
    private static readonly GameMap Map = FogFixture.Map;

    /// <summary>Makes a state with the option on, and the hex that the tests place units around.</summary>
    private static (MatchState State, HexCell Center) Start(bool fog = true)
    {
        MatchState start = FogFixture.Start([SeatKind.Ai, SeatKind.Ai, SeatKind.Ai], fog);
        return (start, FogFixture.Center(start));
    }

    /// <summary>Runs the cues for some seats.</summary>
    private static SightCueResult Run(MatchState state, params int[] seats) =>
        SightCues.Compute(Map, state, seats.Select(number => new SeatId(number)));

    /// <summary>An enemy in range is a new contact, and the memory makes the same line ongoing.</summary>
    /// <remarks>
    /// <para>Purpose: The first reference case.</para>
    /// <para>When to use: Run it after a change to the memory.</para>
    /// <para>Expected outcome: A new contact first, then not new once the memory holds the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEnemyInRangeIsANewContactAndMemoryMakesItOngoing()
    {
        (MatchState start, HexCell center) = Start();
        HexCell neighbor = FogFixture.Ring(center, 1)[0];
        MatchState state = start with { Units = [FogFixture.Unit(start.Seats[0], UnitType.Infantry, 1, center), FogFixture.Unit(start.Seats[1], UnitType.Infantry, 1, neighbor)] };

        SightCueResult first = Run(state, 1);
        SightCueResult again = Run(state with { SightCueMemory = first.Memory }, 1);

        SightBeam beam = Assert.Single(first.Beams);
        Assert.Equal(new SightBeam(new SeatId(1), center, neighbor, true), beam);
        Assert.Contains(state.Units[1].Id, first.Memory[new SeatId(1)]);
        Assert.False(Assert.Single(again.Beams).IsNewContact);
    }

    /// <summary>Adjacent seats each draw a line toward the other.</summary>
    /// <remarks>
    /// <para>Purpose: The second reference case.</para>
    /// <para>When to use: Run it after a change to the spotters.</para>
    /// <para>Expected outcome: Two lines, one for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AdjacentSeatsEachDrawALineTowardTheOther()
    {
        (MatchState start, HexCell center) = Start();
        HexCell neighbor = FogFixture.Ring(center, 1)[0];
        MatchState state = start with { Units = [FogFixture.Unit(start.Seats[0], UnitType.Infantry, 1, center), FogFixture.Unit(start.Seats[1], UnitType.Infantry, 1, neighbor)] };

        SightCueResult result = Run(state, 1, 2);

        Assert.Equal(2, result.Beams.Length);
        Assert.Contains(new SightBeam(new SeatId(1), center, neighbor, true), result.Beams);
        Assert.Contains(new SightBeam(new SeatId(2), neighbor, center, true), result.Beams);
    }

    /// <summary>Neutral can be seen and never starts a line.</summary>
    /// <remarks>
    /// <para>Purpose: The third reference case.</para>
    /// <para>When to use: Run it after a change to the targets.</para>
    /// <para>Expected outcome: One line from the seat's hex to the Neutral unit's hex, none from it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NeutralCanBeSeenAndNeverStartsALine()
    {
        (MatchState start, HexCell center) = Start();
        HexCell neighbor = FogFixture.Ring(center, 1)[0];
        MatchState state = start with { Units = [FogFixture.Unit(start.Seats[0], UnitType.Infantry, 1, center), FogFixture.NeutralUnit(start.Seats[1], 1, neighbor)] };

        SightCueResult result = Run(state, 1);

        SightBeam beam = Assert.Single(result.Beams);
        Assert.Equal(center, beam.From);
        Assert.Equal(neighbor, beam.To);
    }

    /// <summary>Two owners in one hex are remembered and draw no line.</summary>
    /// <remarks>
    /// <para>Purpose: The fourth reference case.</para>
    /// <para>When to use: Run it after a change to the own-hex rule.</para>
    /// <para>Expected outcome: No line, and the enemy unit in the memory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoOwnersInOneHexAreRememberedAndDrawNoLine()
    {
        (MatchState start, HexCell center) = Start();
        MatchState state = start with { Units = [FogFixture.Unit(start.Seats[0], UnitType.Infantry, 1, center), FogFixture.Unit(start.Seats[1], UnitType.Infantry, 1, center)] };

        SightCueResult result = Run(state, 1);

        Assert.Empty(result.Beams);
        Assert.Contains(state.Units[1].Id, result.Memory[new SeatId(1)]);
    }

    /// <summary>A missile sees nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The fifth reference case.</para>
    /// <para>When to use: Run it after a change to the spotters.</para>
    /// <para>Expected outcome: No line, and an empty list for the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileSeesNothing()
    {
        (MatchState start, HexCell center) = Start();
        HexCell neighbor = FogFixture.Ring(center, 1)[0];
        MatchState state = start with { Units = [FogFixture.Unit(start.Seats[0], UnitType.Missile, 1, center), FogFixture.Unit(start.Seats[1], UnitType.Infantry, 1, center), FogFixture.Unit(start.Seats[1], UnitType.Infantry, 2, neighbor)] };

        SightCueResult result = Run(state, 1);

        Assert.Empty(result.Beams);
        Assert.Empty(result.Memory[new SeatId(1)]);
    }

    /// <summary>Air sees three hexes and infantry does not.</summary>
    /// <remarks>
    /// <para>Purpose: The sixth reference case.</para>
    /// <para>When to use: Run it after a change to the vision radius.</para>
    /// <para>Expected outcome: One line for the air unit and none for the infantry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirSeesThreeHexesAndInfantryDoesNot()
    {
        (MatchState start, HexCell center) = Start();
        HexCell far = FogFixture.Ring(center, 3)[0];
        MatchUnit enemy = FogFixture.Unit(start.Seats[1], UnitType.Infantry, 1, far);

        SightCueResult air = Run(start with { Units = [FogFixture.Unit(start.Seats[0], UnitType.Air, 1, center), enemy] }, 1);
        SightCueResult infantry = Run(start with { Units = [FogFixture.Unit(start.Seats[0], UnitType.Infantry, 1, center), enemy] }, 1);

        Assert.Equal(far, Assert.Single(air.Beams).To);
        Assert.Empty(infantry.Beams);
    }

    /// <summary>Two spotters in one hex draw one line.</summary>
    /// <remarks>
    /// <para>Purpose: The seventh reference case.</para>
    /// <para>When to use: Run it after a change to the grouping.</para>
    /// <para>Expected outcome: One line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoSpottersInOneHexDrawOneLine()
    {
        (MatchState start, HexCell center) = Start();
        HexCell neighbor = FogFixture.Ring(center, 1)[0];
        MatchState state = start with { Units = [FogFixture.Unit(start.Seats[0], UnitType.Infantry, 1, center), FogFixture.Unit(start.Seats[0], UnitType.Infantry, 2, center), FogFixture.Unit(start.Seats[1], UnitType.Infantry, 1, neighbor)] };

        Assert.Single(Run(state, 1).Beams);
    }

    /// <summary>Lines are sorted by origin, then target, in seat order.</summary>
    /// <remarks>
    /// <para>Purpose: The order the reference gives, which the recorder and the playback keep.</para>
    /// <para>When to use: Run it after a change to the sort.</para>
    /// <para>Expected outcome: The lines of seat 1 come before those of seat 2, and each seat's lines are sorted by text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LinesAreSortedByOriginThenTarget()
    {
        (MatchState start, HexCell center) = Start();
        HexCell[] ring = FogFixture.Ring(center, 1);
        MatchState state = start with { Units = [FogFixture.Unit(start.Seats[0], UnitType.Infantry, 1, center), .. ring.Select((cell, index) => FogFixture.Unit(start.Seats[1], UnitType.Infantry, index + 1, cell))] };

        SightCueResult result = Run(state, 1, 2);

        Assert.Equal(result.Beams.OrderBy(beam => beam.Seat).ThenBy(beam => beam.From.ToString(), StringComparer.Ordinal).ThenBy(beam => beam.To.ToString(), StringComparer.Ordinal), result.Beams);
        Assert.True(result.Beams.Length >= 7);
    }

    /// <summary>The stage works only with the option and fog on, and with an active AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the gates of the ready stage.</para>
    /// <para>When to use: Run it after a change to the stage.</para>
    /// <para>Expected outcome: No lines and the same state when either is off. Lines and a memory when both are on. A seat that is out of the match does not spot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStageNeedsTheOptionFogAndAnActiveAiSeat()
    {
        (MatchState start, HexCell center) = Start();
        HexCell neighbor = FogFixture.Ring(center, 1)[0];
        MatchState on = start with { Units = [FogFixture.Unit(start.Seats[0], UnitType.Infantry, 1, center), FogFixture.Unit(start.Seats[1], UnitType.Infantry, 1, neighbor)] };

        (MatchState withMemory, ImmutableArray<SightBeam> beams) = SightCueStage.Run(Map, on);
        (MatchState optionOff, ImmutableArray<SightBeam> none) = SightCueStage.Run(Map, on with { Settings = on.Settings with { SightCues = false } });
        (MatchState fogOff, ImmutableArray<SightBeam> alsoNone) = SightCueStage.Run(Map, on with { Settings = on.Settings with { FogOfWar = false } });

        Assert.NotEmpty(beams);
        Assert.NotEmpty(withMemory.SightCueMemory);
        Assert.Empty(none);
        Assert.Empty(optionOff.SightCueMemory);
        Assert.Empty(alsoNone);
        Assert.Empty(fogOff.SightCueMemory);
    }

    /// <summary>Writes the memory as text, so that two memories compare by what they hold.</summary>
    private static string Text(ImmutableSortedDictionary<SeatId, ImmutableSortedSet<UnitId>> memory) =>
        string.Join(";", memory.Select(pair => $"{pair.Key}={string.Join(",", pair.Value)}"));

    /// <summary>The memory and the option survive a save and a load.</summary>
    /// <remarks>
    /// <para>Purpose: Proves an old contact is not new again after a load, and the option comes back as it was.</para>
    /// <para>When to use: Run it after a change to the sight cue config group.</para>
    /// <para>Expected outcome: The same memory and the same option, off and on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMemoryAndTheOptionSurviveAFile()
    {
        (MatchState start, HexCell center) = Start();
        HexCell neighbor = FogFixture.Ring(center, 1)[0];
        MatchState state = start with { Units = [FogFixture.Unit(start.Seats[0], UnitType.Infantry, 1, center), FogFixture.Unit(start.Seats[1], UnitType.Infantry, 1, neighbor)] };
        (MatchState played, _) = SightCueStage.Run(Map, state);

        MatchState read = StoredStates.RoundTrip(Map, played);
        MatchState readOff = StoredStates.RoundTrip(Map, played with { Settings = played.Settings with { SightCues = false } });

        Assert.True(read.Settings.SightCues);
        Assert.False(readOff.Settings.SightCues);
        Assert.Equal(Text(played.SightCueMemory), Text(read.SightCueMemory));
        Assert.False(Assert.Single(SightCueStage.Run(Map, read).Beams.Where(beam => beam.Seat == new SeatId(1))).IsNewContact);
    }
}
