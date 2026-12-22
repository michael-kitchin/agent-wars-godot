using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles;

/// <summary>Tells whose exit flag may end a battle between two parties.</summary>
/// <remarks>
/// <para>Purpose: A model-led party in a battle with a person has no <c>exitBattle</c>, and that includes the stand-in that plays a seat for a player who dropped. Only a person's exit, or the exit of both sides when no person is there, ends the battle.</para>
/// <para>When to use: When a battle prompt is written, when a model's reply is read and when a beat of two parties is marked.</para>
/// <para>Expected outcome: A yes or no for each question, the same for every caller.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleExitRule
{
    /// <summary>Tells whether a person holds the seat of an owner.</summary>
    /// <remarks>
    /// <para>Purpose: A stand-in is not a person, though the battle rules treat its seat as human.</para>
    /// <para>When to use: By the rule's other members.</para>
    /// <para>Expected outcome: True for an owner whose seat has kind human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="owner">The owner.</param>
    public static bool IsPerson(MatchState state, Owner owner)
    {
        ArgumentNullException.ThrowIfNull(state);
        return owner.Seat is { } seat && state.Seats.Any(candidate => candidate.Id == seat && candidate.Kind == SeatKind.Human);
    }

    /// <summary>Tells whether a party's commander may set the exit flag.</summary>
    /// <remarks>
    /// <para>Purpose: The prompt, the answer format and the reply reader use it to leave the field out.</para>
    /// <para>When to use: For a model-led party of a battle.</para>
    /// <para>Expected outcome: True for a battle of two parties, except for a stand-in whose opponent is a person. A plain AI side never meets a person in a battle of two parties, because that battle has the shape of a battle with a human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="own">The party that asks.</param>
    public static bool MayOffer(MatchState state, Battle battle, Owner own)
    {
        ArgumentNullException.ThrowIfNull(battle);
        return battle.Parties.Shape == BattleShape.TwoParty && !MustStay(state, battle, own);
    }

    /// <summary>Tells whether a party is a stand-in that plays against a person.</summary>
    /// <remarks>
    /// <para>Purpose: The reply reader drops the exit flag of such a party, whatever a model sent.</para>
    /// <para>When to use: When a model's reply for a battle is read, and by <see cref="MayOffer"/>.</para>
    /// <para>Expected outcome: True when the party's seat is a stand-in and the other party's seat is held by a person.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="own">The party that asks.</param>
    public static bool MustStay(MatchState state, Battle battle, Owner own)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        Owner other = battle.Parties.Lead == own ? battle.Parties.Opposing : battle.Parties.Lead;
        bool ownStandIn = own.Seat is { } seat && state.Seats.Any(candidate => candidate.Id == seat && candidate.IsStandIn);
        return ownStandIn && IsPerson(state, other);
    }

    /// <summary>Tells whether the exit flags of a beat end a battle between two humans' seats.</summary>
    /// <remarks>
    /// <para>Purpose: A person's exit ends it at once, and a stand-in's never does when a person is the other party. Two stand-ins end it only together, as two AI sides do.</para>
    /// <para>When to use: For a battle whose parties both count as human.</para>
    /// <para>Expected outcome: True when the battle ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="lead">The lead party.</param>
    /// <param name="leadExits">Whether the lead party exits.</param>
    /// <param name="opposing">The other party.</param>
    /// <param name="opposingExits">Whether the other party exits.</param>
    public static bool EndsBetweenHumans(MatchState state, Owner lead, bool leadExits, Owner opposing, bool opposingExits)
    {
        bool leadPerson = IsPerson(state, lead);
        bool opposingPerson = IsPerson(state, opposing);
        return leadPerson || opposingPerson
            ? (leadPerson && leadExits) || (opposingPerson && opposingExits)
            : leadExits && opposingExits;
    }
}
