using System.Text.Json;
using AgentWars.Core.Memories;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Memories;

/// <summary>Tests what happens to a commander's memory on a knockout and on a view.</summary>
/// <remarks>
/// <para>Purpose: Ports the memory cases of the reference's knockout test, and proves that no memory reaches a seat's view.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: A knockout clears the fallen seat's private memory and keeps what the reference keeps, and a view holds none of it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderMemoryTests
{
    /// <summary>Gives the six-seat sample every seat a full memory.</summary>
    /// <remarks>
    /// <para>Purpose: A knockout and a view are tried against memories that hold every part.</para>
    /// <para>When to use: By every test of this class.</para>
    /// <para>Expected outcome: The state whose seats 1 and 2 hold the rich and the variant memory, and the rest the minimal one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Full()
    {
        MatchState state = StoredStates.SixSeats();
        MatchUnit[] units = [.. state.Units.Take(6)];
        AgentWars.Core.Geometry.HexCell[] land = [.. StoredStates.Map("global").Hexes.Keys.Order().Take(8)];
        return state
            .WithSeat(new SeatId(1), seat => seat with { Memory = StoredMemories.Rich(units, land) })
            .WithSeat(new SeatId(2), seat => seat with { Memory = StoredMemories.Variant(units, land) });
    }

    /// <summary>A knockout clears the private memory of the fallen seat only.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's rule that the notes, callbacks, combat and loss rows of a knocked-out seat go, and its contact list is emptied, while the broadcasts, turn notes and campaign stay as history.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The fallen seat has the private parts empty and the kept parts unchanged, and another seat is unchanged except that the fallen seat leaves its spared sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockoutClearsTheFallenSeatsPrivateMemory()
    {
        MatchState state = Full();
        CommanderMemory before = state.Seats[0].Memory;
        MatchState after = KnockoutConsequences.Apply(state, new SeatId(1));
        CommanderMemory memory = after.Seats[0].Memory;
        Assert.Empty(memory.Entries);
        Assert.Empty(memory.Callbacks);
        Assert.Empty(memory.CombatSinceConsultation);
        Assert.Empty(memory.LossEvents);
        Assert.Empty(memory.NewContacts);
        Assert.Empty(memory.Operations);
        Assert.Empty(memory.SparedSides);
        Assert.Equal((true, true, true), (memory.OperationOffer == AgentWars.Core.Operations.OperationOffer.Empty, memory.Posture is null, memory.OperationNote is null));
        Assert.Null(memory.OperationEventTurn);
        Assert.Equal(before.TurnNotes, memory.TurnNotes);
        Assert.Equal(before.Broadcasts, memory.Broadcasts);
        Assert.Equal(before.Campaign, memory.Campaign);
        Assert.Equal(before.LastConsultationTurn, memory.LastConsultationTurn);
        Assert.Equal(before.ToolLimitExceeded, memory.ToolLimitExceeded);
    }

    /// <summary>A knockout removes the fallen seat from the sides that others spare.</summary>
    /// <remarks>
    /// <para>Purpose: A spared side that no longer exists would keep a stale entry in another seat's list.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: Seat 1 spares seats 1 and 2 in the sample, and after seat 2 falls seat 1 spares only seat 1's own entry, while the memory of seats that never listed the fallen seat is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockoutRemovesTheFallenSeatFromOtherSeatsSparedSides()
    {
        MatchState state = Full();
        Assert.True(state.Seats[0].Memory.Spares(new SeatId(2)));
        MatchState after = KnockoutConsequences.Apply(state, new SeatId(2));
        Assert.False(after.Seats[0].Memory.Spares(new SeatId(2)));
        Assert.True(after.Seats[0].Memory.Spares(new SeatId(1)));
        Assert.Equal(state.Seats[0].Memory.Entries, after.Seats[0].Memory.Entries);
        Assert.Equal(state.Seats[2].Memory, after.Seats[2].Memory);
    }

    /// <summary>No view of any seat holds a word of any memory.</summary>
    /// <remarks>
    /// <para>Purpose: A commander's memory is private to the host, so the projection must never copy it, whichever seat is asked.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The JSON of every seat's view holds none of the marker texts of the filled memories.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MemoryNeverReachesAView()
    {
        MatchState state = Full();
        string[] markers = ["Hold the coast.", "We ask for peace.", "Day 2. Our lines hold.", "Take the capital.", "Day 6. We hold.", "operations are full.", "Take the port."];
        foreach (MatchSeat seat in state.Seats)
        {
            string json = JsonSerializer.Serialize(MatchViewProjection.For(StoredStates.Map("global"), state, seat.Id));
            Assert.All(markers, marker => Assert.DoesNotContain(marker, json, StringComparison.Ordinal));
        }
    }
}
