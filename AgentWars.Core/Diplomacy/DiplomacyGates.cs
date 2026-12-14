using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>The switches that decide whether talk and agreements are in play.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>aiMessagesGate.ts</c>, <c>sideMessageModeGate.ts</c> and <c>sideAgreementGate.ts</c>, reading the match state where the reference reads its database. The talk flag stands for the reference's environment flag that turns all talk off. It exists for golden data and tests, and the runner never switches it off.</para>
/// <para>When to use: By the prompts, the talk stage and the checks of messages. Read the flag from <c>ConsultSettings.Messages</c>.</para>
/// <para>Expected outcome: Booleans, the mode and the offered kinds. Agreements are in play only while AI messages are on and at least one kind is offered.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DiplomacyGates
{
    /// <summary>Tells whether AI commanders talk to each other.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>areAiMessagesEnabled</c>.</para>
    /// <para>When to use: Before a talk round or an agreement is considered.</para>
    /// <para>Expected outcome: False when talk is switched off, else the match option.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="talkEnabled">False when all talk is switched off.</param>
    public static bool AiMessagesEnabled(MatchState state, bool talkEnabled)
    {
        ArgumentNullException.ThrowIfNull(state);
        return talkEnabled && state.Settings.Diplomacy.AiMessages;
    }

    /// <summary>Tells whether any human seat is still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: A human who is out counts as no human.</para>
    /// <para>When to use: When the mode is picked.</para>
    /// <para>Expected outcome: True when a human seat has not been knocked out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    public static bool HumanActive(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Seats.Any(seat => seat.Kind == SeatKind.Human && seat.IsActive);
    }

    /// <summary>Reads the mode of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>readSideMessageMode</c> for any number of humans.</para>
    /// <para>When to use: When messages between sides are checked or offered.</para>
    /// <para>Expected outcome: The mode.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="talkEnabled">False when all talk is switched off.</param>
    public static SideMessageMode Mode(MatchState state, bool talkEnabled)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Reading the message mode");
        return SideMessageModes.For(talkEnabled, state.Settings.Diplomacy.AiMessages, HumanActive(state));
    }

    /// <summary>Tells whether two seats may exchange messages.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>mayExchangeSideMessages</c>. A seat is a human here when it is a human seat that is still in the match.</para>
    /// <para>When to use: Before a message between two seats is accepted.</para>
    /// <para>Expected outcome: The answer of <see cref="SideMessageModes.MayExchange"/> for the mode of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="talkEnabled">False when all talk is switched off.</param>
    /// <param name="first">One seat.</param>
    /// <param name="second">The other seat.</param>
    public static bool MayExchange(MatchState state, bool talkEnabled, SeatId first, SeatId second)
    {
        ArgumentNullException.ThrowIfNull(state);
        bool IsActiveHuman(SeatId seat) => state.Seats.Any(candidate => candidate.Id == seat && candidate.Kind == SeatKind.Human && candidate.IsActive);
        return SideMessageModes.MayExchange(Mode(state, talkEnabled), first, second, IsActiveHuman);
    }

    /// <summary>Tells whether the match offers any kind of agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sideAgreementKindsOffered</c>.</para>
    /// <para>When to use: When agreements are considered.</para>
    /// <para>Expected outcome: True when at least one kind has a cap above zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    public static bool KindsOffered(MatchState state) => AgreementAvailability.Read(state).Kinds.Count > 0;

    /// <summary>Lists the pact kinds that the match offers.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>offeredPactKinds</c>.</para>
    /// <para>When to use: When a commander is told which pacts it may record.</para>
    /// <para>Expected outcome: Nothing while agreements are not in play, else the pact kinds with a cap above zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="talkEnabled">False when all talk is switched off.</param>
    public static IReadOnlyList<AgreementKind> OfferedPactKinds(MatchState state, bool talkEnabled)
    {
        if (!AgreementsEnabled(state, talkEnabled))
        {
            return [];
        }

        IReadOnlyList<AgreementKind> offered = AgreementAvailability.Read(state).Kinds;
        return [.. AgreementNames.PactKinds.Where(offered.Contains)];
    }

    /// <summary>Tells whether agreements are in play on the world map.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sideAgreementsEnabled</c> for the strategic stage. Battles are not ported yet, so the tactical stage has no gate.</para>
    /// <para>When to use: Before a prompt lists agreements or a reply's agreements are recorded.</para>
    /// <para>Expected outcome: True while AI messages are on and at least one kind is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="talkEnabled">False when all talk is switched off.</param>
    public static bool AgreementsEnabled(MatchState state, bool talkEnabled) => AiMessagesEnabled(state, talkEnabled) && KindsOffered(state);

    /// <summary>Reads the wording flags of the contract about holding automatic fire.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>holdAutomaticFireAgainstWording</c> and <c>holdFirePromisesAllowed</c>.</para>
    /// <para>When to use: When the paragraph and the talk bullet about holding fire are written.</para>
    /// <para>Expected outcome: The Messages section is shown unless the mode is off. Promises are allowed while AI messages are on and a pact kind is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="talkEnabled">False when all talk is switched off.</param>
    public static HoldFireWording HoldFireWording(MatchState state, bool talkEnabled)
    {
        IReadOnlyList<AgreementKind> offered = AgreementAvailability.Read(state).Kinds;
        bool promises = AiMessagesEnabled(state, talkEnabled) && AgreementNames.PactKinds.Any(offered.Contains);
        return new HoldFireWording(Mode(state, talkEnabled) != SideMessageMode.Off, promises);
    }
}
