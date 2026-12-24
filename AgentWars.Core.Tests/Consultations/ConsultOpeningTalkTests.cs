using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Tests the split of the opening into a decision and a workspace.</summary>
/// <remarks>
/// <para>Purpose: Proves that a seat whose policy says no is consulted when a message is unread, and only then, and that the two halves give what the single opening gives.</para>
/// <para>When to use: Run with the consultation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultOpeningTalkTests
{
    /// <summary>A decision that the policy made against a consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a case start from a seat that its policy leaves alone.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: A decision with no events and no consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state the decision holds.</param>
    private static ConsultDecision No(MatchState state) => new(state, [], [], false, false);

    /// <summary>A seat is consulted for an unread message and not otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that a message can request a consultation when the policy does not.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No workspace without a message, and a workspace with a decision that now consults once a message from another seat is unread.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnreadMessageConsultsASeatThatThePolicyLeftAlone()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState quiet = DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        MatchState told = quiet with { Diplomacy = MessageRules.AddSent(quiet.Diplomacy, new SeatId(2), new SeatId(1), "Hello.", 1).Diplomacy };
        var settings = new ConsultSettings();

        ConsultOpened without = ConsultOpening.Begin(map, quiet, new SeatId(1), No(quiet), settings);
        ConsultOpened with = ConsultOpening.Begin(map, told, new SeatId(1), No(told), settings);

        Assert.Null(without.Workspace);
        Assert.False(without.Decision.Consult);
        Assert.NotNull(with.Workspace);
        Assert.True(with.Decision.Consult);
        Assert.Equal(1, ConsultOpening.UnreadPromptMessages(told, new SeatId(1)));
        Assert.Equal(0, ConsultOpening.UnreadPromptMessages(told, new SeatId(2)));
    }

    /// <summary>No message is unread when nobody may exchange messages.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that the mode off counts none.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Zero, though a message is stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoMessageIsUnreadWhenMessagesAreOff()
    {
        MatchState quiet = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { AiMessages = false });
        MatchState told = quiet with { Diplomacy = MessageRules.AddSent(quiet.Diplomacy, new SeatId(2), new SeatId(1), "Hello.", 1).Diplomacy };

        Assert.Equal(0, ConsultOpening.UnreadPromptMessages(told, new SeatId(1)));
    }

    /// <summary>A commander that runs without messages is not consulted for one.</summary>
    /// <remarks>
    /// <para>Purpose: With the messages setting off the prompt shows no message, so a consultation for one would cost a call and leave the message unread for the next turn.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No workspace, though a message is unread.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACommanderWithoutMessagesIsNotConsultedForOne()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState quiet = DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        MatchState told = quiet with { Diplomacy = MessageRules.AddSent(quiet.Diplomacy, new SeatId(2), new SeatId(1), "Hello.", 1).Diplomacy };

        ConsultOpened opened = ConsultOpening.Begin(map, told, new SeatId(1), No(told), new ConsultSettings { Messages = false });

        Assert.Null(opened.Workspace);
        Assert.False(opened.Decision.Consult);
    }

    /// <summary>The two halves give what the single opening gives.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that splitting the opening changed nothing for a caller with no talk between the halves.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The same decision and the same planning, for a consulted seat and for one that is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHalvesGiveWhatTheSingleOpeningGives()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        var settings = new ConsultSettings();

        foreach (ConsultMode mode in new[] { ConsultMode.EveryTurn, ConsultMode.Events })
        {
            ConsultOpened whole = ConsultOpening.Open(map, state, new SeatId(1), null, mode, settings);
            ConsultDecision decision = ConsultOpening.Evaluate(map, state, new SeatId(1), null, mode, settings);
            ConsultOpened parts = ConsultOpening.Begin(map, decision.State, new SeatId(1), decision, settings);

            Assert.Equal((whole.Decision.Consult, whole.Decision.PolicyOnly, whole.Decision.Overrides.Select(row => row.Type).Order(StringComparer.Ordinal).Aggregate(string.Empty, (all, type) => $"{all},{type}")), (parts.Decision.Consult, parts.Decision.PolicyOnly, parts.Decision.Overrides.Select(row => row.Type).Order(StringComparer.Ordinal).Aggregate(string.Empty, (all, type) => $"{all},{type}")));
            Assert.Equal(whole.Workspace is null, parts.Workspace is null);
            Assert.Equal(whole.Planning.Memory, parts.Planning.Memory);
        }
    }
}
