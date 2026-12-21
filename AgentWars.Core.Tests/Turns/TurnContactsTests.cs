using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Tests that the new contacts of a seat that no commander leads are written.</summary>
/// <remarks>
/// <para>Purpose: The reference writes the list of newly seen units for every side, a player's too. The comparison of the match with a player finds it turn by turn, and this test pins the write itself.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: The named seats hold the given contacts and the others keep theirs.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TurnContactsTests
{
    /// <summary>The contacts are set for the named seat only.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the write of the human seats' contacts.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Seat one holds one contact, and seat two is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ContactsAreWrittenForTheNamedSeatOnly()
    {
        (GameMap _, MatchState state) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId named = state.Seats[0].Id;
        UnitId seen = state.Units.First(unit => unit.Owner != Owner.Of(named)).Id;
        MatchState changed = TurnMemoryWrites.WithContacts(state, new Dictionary<SeatId, ImmutableArray<UnitId>> { [named] = [seen] });
        Assert.Equal([seen], changed.Seats[0].Memory.NewContacts);
        Assert.Equal(state.Seats[1].Memory.NewContacts, changed.Seats[1].Memory.NewContacts);
    }
}
