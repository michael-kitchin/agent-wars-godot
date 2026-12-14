using System.Collections.Immutable;
using AgentWars.Core.Campaigns;

namespace AgentWars.Core.Replies;

/// <summary>Everything a reply says, read and not yet applied.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>ParsedOrdersResponse</c>. Reading changes nothing in the match, so the rows keep what the reference decides while it applies them (standing orders, cargo, embarking) for the step that applies them.</para>
/// <para>When to use: Returned by <see cref="ReplyReader.Read"/>.</para>
/// <para>Expected outcome: Rows in the order the model wrote them, and the reasons for rows that were dropped while reading, grouped as the reference lists them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ParsedReply
{
    /// <summary>Gets the strategy text, trimmed, or an empty string.</summary>
    public string Strategy { get; init; } = string.Empty;

    /// <summary>Gets the propaganda text, cleaned, or an empty string.</summary>
    public string Propaganda { get; init; } = string.Empty;

    /// <summary>Gets a value that says whether the reply asked to leave a battle.</summary>
    public bool ExitBattle { get; init; }

    /// <summary>Gets the order rows after grouped rows are split, with the rows refused while reading.</summary>
    public ImmutableArray<OrderEntry> Orders { get; init; } = [];

    /// <summary>Gets the number of rows the reply gave for orders, air strikes, ferries, air drops and missiles, after grouped rows are split.</summary>
    public int ExpandedActorRowCount { get; init; }

    /// <summary>Gets the production rows that were readable.</summary>
    public ImmutableArray<ProductionEntry> Production { get; init; } = [];

    /// <summary>Gets the reasons production rows were refused while reading.</summary>
    public ImmutableArray<string> ProductionDrops { get; init; } = [];

    /// <summary>Gets the air strikes that were readable.</summary>
    public ImmutableArray<AirStrikeRow> AirStrikes { get; init; } = [];

    /// <summary>Gets the ferry orders that were readable.</summary>
    public ImmutableArray<UnitCellRow> Ferries { get; init; } = [];

    /// <summary>Gets the air drops that were readable.</summary>
    public ImmutableArray<UnitCellRow> AirDrops { get; init; } = [];

    /// <summary>Gets the missile launches that were readable.</summary>
    public ImmutableArray<UnitCellRow> Missiles { get; init; } = [];

    /// <summary>Gets the event subscriptions.</summary>
    public ImmutableArray<ParsedCallback> Callbacks { get; init; } = [];

    /// <summary>Gets the memory writes and deletes.</summary>
    public ImmutableArray<MemoryUpdate> MemoryUpdates { get; init; } = [];

    /// <summary>Gets the campaign target code, or null.</summary>
    public string? CampaignTarget { get; init; }

    /// <summary>Gets the operation commands.</summary>
    public ImmutableArray<OperationCommand> Operations { get; init; } = [];

    /// <summary>Gets the chosen posture, or null.</summary>
    public Posture? Posture { get; init; }

    /// <summary>Gets what the reply asks for the held automatic fire list, or null for nothing.</summary>
    public HoldChoice? HoldChoice { get; init; }

    /// <summary>The decisions about agreements that the reply names.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>agreementDecisions</c> of the reference.</para>
    /// <para>When to use: Read when the reply's choices are applied.</para>
    /// <para>Expected outcome: The usable decisions, which are empty while agreements are not in play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ParsedAgreementDecision> AgreementDecisions { get; init; } = [];

    /// <summary>Gets the reasons for the air strike, ferry, air drop, missile, operation, campaign target, posture and held fire fields, in the order the reference lists them.</summary>
    public ImmutableArray<string> OtherDrops { get; init; } = [];
}
