using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks the gates that decide whether talk and agreements are in play.</summary>
/// <remarks>
/// <para>Purpose: Checks the gates that decide whether talk and agreements are in play.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Cases of <c>aiMessagesGate.test.ts</c>, <c>sideMessageModeGate.test.ts</c> and <c>sideAgreementGate.test.ts</c> that do not read a database or an environment variable, and the cases for several humans.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DiplomacyGatesTests
{
    /// <summary>AI messages are on in a fresh match, and the option turns them off and on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first two cases of <c>aiMessagesGate.test.ts</c>. The reference stores 0 and 1 in its database. Here the option is a setting of the match.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: On by default, off with the option off, and on again.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AiMessagesAreOnInAFreshMatchAndFollowTheStoredOption()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        Assert.True(DiplomacyGates.AiMessagesEnabled(state, true));

        MatchState off = DiplomacyMatches.With(state, new DiplomacySettings { AiMessages = false });
        Assert.False(DiplomacyGates.AiMessagesEnabled(off, true));
        Assert.True(DiplomacyGates.AiMessagesEnabled(DiplomacyMatches.With(off, new DiplomacySettings { AiMessages = true }), true));
    }

    /// <summary>The flag for golden data turns AI messages off even when the option is on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case of <c>aiMessagesGate.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The gate is closed, the mode is off, and no agreement is in play.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheTalkFlagTurnsAiMessagesOffEvenWhenTheOptionIsOn()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);

        Assert.False(DiplomacyGates.AiMessagesEnabled(state, false));
        Assert.Equal(SideMessageMode.Off, DiplomacyGates.Mode(state, false));
        Assert.False(DiplomacyGates.AgreementsEnabled(state, false));
    }

    /// <summary>A match with AI-to-AI messages on is all.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case of <c>sideMessageModeGate.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The mode is all, and two AI seats may exchange messages.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMatchWithAiMessagesOnIsAll()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);

        Assert.Equal(SideMessageMode.All, DiplomacyGates.Mode(state, true));
        Assert.True(DiplomacyGates.MayExchange(state, true, state.Seats[1].Id, state.Seats[2].Id));
    }

    /// <summary>With AI-to-AI messages off and a human seat the mode is human only, and only the human pairs may exchange messages.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Human with AI both ways, and not two AI seats.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void WithAiMessagesOffAndAHumanTheModeIsHumanOnly()
    {
        MatchState state = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { AiMessages = false });
        SeatId human = state.Seats[0].Id;

        Assert.Equal(SideMessageMode.HumanOnly, DiplomacyGates.Mode(state, true));
        Assert.True(DiplomacyGates.MayExchange(state, true, human, state.Seats[1].Id));
        Assert.True(DiplomacyGates.MayExchange(state, true, state.Seats[1].Id, human));
        Assert.False(DiplomacyGates.MayExchange(state, true, state.Seats[1].Id, state.Seats[2].Id));
    }

    /// <summary>A human seat that is out of the match counts as no human.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With AI messages off and the only human out, the mode is off.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AHumanSeatThatIsOutCountsAsNoHuman()
    {
        MatchState state = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { AiMessages = false });
        MatchState out1 = DiplomacyMatches.KnockOut(state, state.Seats[0].Id);

        Assert.False(DiplomacyGates.HumanActive(out1));
        Assert.Equal(SideMessageMode.Off, DiplomacyGates.Mode(out1, true));
    }

    /// <summary>With two humans of whom one is out, the mode still counts a human.</summary>
    /// <remarks>
    /// <para>Purpose: New: the reference knows one human, and this port counts any human seat that is still in the match.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The mode is human only, and a pair with the human who is still in may write, but not a pair with the one who is out.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheModeWithSeveralHumansOneOfThemOut()
    {
        MatchState state = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Human, SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { AiMessages = false });
        MatchState later = DiplomacyMatches.KnockOut(state, state.Seats[0].Id);

        Assert.Equal(SideMessageMode.HumanOnly, DiplomacyGates.Mode(later, true));
        Assert.True(DiplomacyGates.MayExchange(later, true, state.Seats[1].Id, state.Seats[2].Id));
        Assert.False(DiplomacyGates.MayExchange(later, true, state.Seats[0].Id, state.Seats[2].Id));
        Assert.False(DiplomacyGates.MayExchange(later, true, state.Seats[2].Id, state.Seats[3].Id));
    }

    /// <summary>With only humans, or only AIs, the mode follows the option.</summary>
    /// <remarks>
    /// <para>Purpose: New: a match with no AI has no AI messages to switch, and a match with no human has none to a human.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only humans with AI messages off is human only, and only AIs with them off is off.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheModeWithOnlyHumansAndWithOnlyAis()
    {
        MatchState humans = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Human), new DiplomacySettings { AiMessages = false });
        MatchState ais = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { AiMessages = false });

        Assert.Equal(SideMessageMode.HumanOnly, DiplomacyGates.Mode(humans, true));
        Assert.True(DiplomacyGates.MayExchange(humans, true, humans.Seats[0].Id, humans.Seats[1].Id));
        Assert.Equal(SideMessageMode.Off, DiplomacyGates.Mode(ais, true));
        Assert.Equal(SideMessageMode.All, DiplomacyGates.Mode(DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai), true));
    }

    /// <summary>Strategic agreements follow the talk switch.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the strategic half of the first case of <c>sideAgreementGate.test.ts</c>. The tactical half waits for battles.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Agreements are in play with talk on and out with talk off.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void StrategicAgreementsFollowTheTalkSwitch()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);

        Assert.True(DiplomacyGates.AgreementsEnabled(state, true));
        Assert.False(DiplomacyGates.AgreementsEnabled(state, false));
    }

    /// <summary>With default choices the gates are open and both pact kinds are offered.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Agreements are in play and the two pact kinds are offered, in order.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void WithDefaultChoicesTheGatesAreOpenAndBothPactKindsAreOffered()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);

        Assert.True(DiplomacyGates.AgreementsEnabled(state, true));
        Assert.Equal([AgreementKind.NonAggression, AgreementKind.CeasefireInPlace], DiplomacyGates.OfferedPactKinds(state, true));
    }

    /// <summary>With every kind off the gates are closed and no pact kind is offered.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No kind is offered, agreements are out, and no pact kind is offered.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void WithEveryKindOffTheGatesAreClosedAndNoPactKindIsOffered()
    {
        MatchState state = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { Agreements = AgreementOptions.All(AgreementAllowance.Off) });

        Assert.False(DiplomacyGates.KindsOffered(state));
        Assert.False(DiplomacyGates.AgreementsEnabled(state, true));
        Assert.Empty(DiplomacyGates.OfferedPactKinds(state, true));
    }

    /// <summary>A pact kind that is off is not offered, and the gates stay open.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only ceasefire in place is offered.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void APactKindThatIsOffIsNotOfferedAndTheGatesStayOpen()
    {
        MatchState state = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { Agreements = AgreementOptions.Default with { NonAggression = AgreementAllowance.Off } });

        Assert.True(DiplomacyGates.AgreementsEnabled(state, true));
        Assert.Equal([AgreementKind.CeasefireInPlace], DiplomacyGates.OfferedPactKinds(state, true));
    }

    /// <summary>With AI-to-AI messages off and a human player, agreements and promises stay off, and the list is in the Messages section.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sixth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Agreements are out, promises are not allowed, and the Messages section is shown.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void WithAiMessagesOffAndAHumanAgreementsAndPromisesStayOff()
    {
        MatchState state = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { AiMessages = false });

        Assert.False(DiplomacyGates.AgreementsEnabled(state, true));
        Assert.Equal(new HoldFireWording(true, false), DiplomacyGates.HoldFireWording(state, true));
    }

    /// <summary>The kinds that are offered follow the number of sides still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: New: two sides with the default options offer no kind, and a side that falls takes a kind with it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With two sides, limited kinds are not offered. With three, all but the joint action are, and two sides left after a knockout take them away again.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheCapsFollowTheSidesThatAreStillIn()
    {
        MatchState two = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai);
        Assert.False(DiplomacyGates.KindsOffered(two));

        MatchState three = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        Assert.Equal(1, AgreementAvailability.Read(three).Caps.NonAggression);
        Assert.Equal(1, AgreementAvailability.Read(three).Caps.JointAction);
        Assert.True(DiplomacyGates.KindsOffered(three));
        Assert.False(DiplomacyGates.KindsOffered(DiplomacyMatches.KnockOut(three, three.Seats[2].Id)));
    }

}
