using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Views;

/// <summary>What a human seat may know of its diplomacy.</summary>
/// <remarks>
/// <para>Purpose: The part of a player's view that says whom they may write to, what they have written and not sent, and which agreements an AI has recorded with them.</para>
/// <para>When to use: In the view of a human seat. The view of an AI seat, a scripted commander and an observer has <see cref="None"/>.</para>
/// <para>Expected outcome: An immutable value. The messages themselves are not here, because the view is sent again after every edit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="CanWritePublic">True when the seat may write to Public.</param>
/// <param name="Recipients">The seats it may write to now, in seat order.</param>
/// <param name="Drafts">Only the seat's own drafts.</param>
/// <param name="Agreements">The agreements that an AI recorded with this seat as its partner.</param>
public sealed record SeatDiplomacy(bool CanWritePublic, ImmutableArray<SeatId> Recipients, ImmutableArray<MessageDraft> Drafts, ImmutableArray<AgreementWithYou> Agreements)
{
    /// <summary>The diplomacy of a view that has none.</summary>
    /// <remarks>
    /// <para>Purpose: The default of a view that is built without it.</para>
    /// <para>When to use: For an AI seat, an observer, and code that builds a view directly.</para>
    /// <para>Expected outcome: No Public, no recipients, no drafts and no agreements.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static SeatDiplomacy None { get; } = new(false, [], [], []);
}

/// <summary>An agreement that an AI recorded with a player, as the player sees it.</summary>
/// <remarks>
/// <para>Purpose: The player sees the commander, the kind, the turns and the state, and nothing else: not the terms, the zone, the third side, the reason, the intent, the commander's decision, the limit notes, the stances, the trust and threat, nor who broke it.</para>
/// <para>When to use: In <see cref="SeatDiplomacy.Agreements"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Commander">The AI seat that recorded it.</param>
/// <param name="Kind">The kind of agreement.</param>
/// <param name="StartTurn">The turn it started.</param>
/// <param name="EndTurn">The last turn it holds.</param>
/// <param name="State">Where it stands.</param>
public sealed record AgreementWithYou(SeatId Commander, AgreementKind Kind, int StartTurn, int EndTurn, AgreementState State);

/// <summary>Where an agreement with a player stands.</summary>
/// <remarks>
/// <para>Purpose: Folds the two ways to break an agreement into one, so the player does not learn who broke it.</para>
/// <para>When to use: In <see cref="AgreementWithYou"/>.</para>
/// <para>Expected outcome: One value for each agreement.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AgreementState
{
    /// <summary>Offered and not yet in force.</summary>
    Proposed,

    /// <summary>In force.</summary>
    Active,

    /// <summary>Ended by one of the sides or by the game.</summary>
    Ended,

    /// <summary>Broken by one of the sides.</summary>
    Broken,

    /// <summary>Past its last turn.</summary>
    Expired,

    /// <summary>Open, but a side that it needs is out of the match.</summary>
    Lapsed,
}
