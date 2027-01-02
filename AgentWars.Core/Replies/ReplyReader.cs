using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Memories;

namespace AgentWars.Core.Replies;

/// <summary>Reads the text of a model's reply into rows, and changes nothing.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>parseOrdersResponse</c>. Each candidate object of the text is tried in order. A candidate is skipped when it has no usable <c>orders</c> list or still carries the old top-level <c>movementOrders</c> or <c>rangedAttacks</c> lists.</para>
/// <para>When to use: On every reply, before its rows are applied. The consultation reads the first reply, and a repaired one.</para>
/// <para>Expected outcome: A <see cref="ParsedReply"/>, or null when no candidate is an envelope.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReplyReader
{
    /// <summary>The posture names, joined for the reason that tells the model what it may write.</summary>
    /// <remarks>
    /// <para>Purpose: Built from the posture list, so the reason cannot drift from the postures the game has.</para>
    /// <para>When to use: When a <c>posture</c> field is dropped.</para>
    /// <para>Expected outcome: The names in posture order, separated by a comma and a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string PostureList = string.Join(", ", Enum.GetValues<Posture>().Select(Postures.Name));

    /// <summary>Reads a reply.</summary>
    /// <remarks>
    /// <para>Purpose: The reader's single entry. The drop reasons of the order rows are not here, because they depend on how the match changes while the rows are applied. The others are, in the order the reference lists them.</para>
    /// <para>When to use: Before applying any row.</para>
    /// <para>Expected outcome: The parsed reply, or null.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when an argument is null.</para>
    /// </remarks>
    /// <param name="content">The reply text.</param>
    /// <param name="context">The match facts.</param>
    public static ParsedReply? Read(string content, ReplyContext context)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(context);
        foreach (JsonObject envelope in ReplyJsonText.Envelopes(content))
        {
            if (envelope["movementOrders"] is JsonArray { Count: > 0 } || envelope["rangedAttacks"] is JsonArray { Count: > 0 })
            {
                continue;
            }

            return ReadEnvelope(envelope, context);
        }

        return null;
    }

    /// <summary>Cleans the text of a broadcast.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>cleanPropagandaText</c>: invisible direction and zero-width marks go, white space runs become one space, other control characters go, and the text is cut to 280 characters, counting each code point once. Unlike the reference, a dummy word in place of a broadcast counts as none (<see cref="BroadcastFiller"/>).</para>
    /// <para>When to use: On the <c>propaganda</c> field of a reply.</para>
    /// <para>Expected outcome: The cleaned text. An empty string for filler and for a field that is not a string.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    public static string CleanPropaganda(string? text)
    {
        string cleaned = text is null ? string.Empty : SideMessageText.Clean(text, PropagandaLimit);
        return BroadcastFiller.IsFiller(cleaned) ? string.Empty : cleaned;
    }

    /// <summary>The most characters of a broadcast.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>PROPAGANDA_MAX_CHARS</c>.</para>
    /// <para>When to use: When cleaning a broadcast.</para>
    /// <para>Expected outcome: 280.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int PropagandaLimit = 280;

    /// <summary>Reads every field of one envelope object into a parsed reply.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the order rows, the production rows, the operations, the callbacks and the memory, target and posture fields, and gathers the reasons for dropped rows in the order the reference lists them.</para>
    /// <para>When to use: By <see cref="Read"/>, for the first candidate that is an envelope.</para>
    /// <para>Expected outcome: The parsed reply. A field that is absent or unusable gives an empty value, plus a drop reason where the reference gives one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="envelope">The reply object.</param>
    /// <param name="context">The match facts.</param>
    private static ParsedReply ReadEnvelope(JsonObject envelope, ReplyContext context)
    {
        IReadOnlyList<JsonNode?> orderRows = ReplyOrderRows.Expand(envelope["orders"]);
        IReadOnlyList<JsonNode?> strikeRows = ReplyOrderRows.Expand(envelope["airStrikes"]);
        IReadOnlyList<JsonNode?> ferryRows = ReplyOrderRows.Expand(envelope["ferryOrders"]);
        IReadOnlyList<JsonNode?> dropRows = ReplyOrderRows.Expand(envelope["airDrops"]);
        IReadOnlyList<JsonNode?> missileRows = ReplyOrderRows.Expand(envelope["missileLaunches"]);
        ImmutableArray<OrderEntry> orders = ReplyOrderRows.Read(orderRows, context);
        (ImmutableArray<AirStrikeRow> strikes, ImmutableArray<string> strikeDrops) = ReplyRows.AirStrikes(strikeRows, context);
        (ImmutableArray<UnitCellRow> ferries, ImmutableArray<string> ferryDrops) = ReplyRows.Ferries(ferryRows, context);
        (ImmutableArray<UnitCellRow> airDrops, ImmutableArray<string> airDropDrops) = ReplyRows.AirDrops(dropRows, context);
        (ImmutableArray<UnitCellRow> missiles, ImmutableArray<string> missileDrops) = ReplyRows.Missiles(missileRows, context);
        (ImmutableArray<ProductionEntry> production, ImmutableArray<string> productionDrops) = ProductionOf(envelope, context);
        (ImmutableArray<OperationCommand> operations, ImmutableArray<string> operationDrops) = context.Tactical ? ([], []) : ReplyOperationRows.Operations(envelope["operations"], envelope.ContainsKey("operations"));
        (HoldChoice? hold, ImmutableArray<string> holdDrops) = ReplyOperationRows.Hold(envelope["holdAutomaticFireAgainst"]);
        ImmutableArray<string>.Builder other = ImmutableArray.CreateBuilder<string>();
        other.AddRange(strikeDrops);
        other.AddRange(ferryDrops);
        other.AddRange(airDropDrops);
        other.AddRange(missileDrops);
        other.AddRange(operationDrops);
        string? target = CampaignTarget(envelope, context, other);
        Posture? posture = PostureOf(envelope, context, other);
        other.AddRange(holdDrops);
        (ImmutableArray<ParsedAgreementDecision> decisions, ImmutableArray<string> decisionDrops) = context.AgreementDecisions && !context.Tactical ? AgreementDecisionRows.Read(envelope["agreementDecisions"], envelope.ContainsKey("agreementDecisions")) : ([], []);
        other.AddRange(decisionDrops);
        return new ParsedReply
        {
            Strategy = JsValues.Text(envelope["strategy"]) is { } strategy ? ReplyJsonText.JsTrim(strategy) : string.Empty,
            Propaganda = CleanPropaganda(JsValues.Text(envelope["propaganda"])),
            ExitBattle = envelope["exitBattle"] is JsonValue flag && flag.GetValueKind() == System.Text.Json.JsonValueKind.True,
            Orders = orders,
            ExpandedActorRowCount = orderRows.Count + strikeRows.Count + ferryRows.Count + dropRows.Count + missileRows.Count,
            Production = production,
            ProductionDrops = productionDrops,
            AirStrikes = strikes,
            Ferries = ferries,
            AirDrops = airDrops,
            Missiles = missiles,
            Callbacks = ReplyCallbacks.Callbacks(envelope["callbacks"], context),
            MemoryUpdates = ReplyCallbacks.MemoryUpdates(envelope["memoryUpdates"]),
            CampaignTarget = target,
            Operations = operations,
            Posture = posture,
            HoldChoice = hold,
            AgreementDecisions = decisions,
            OtherDrops = other.ToImmutable(),
        };
    }

    /// <summary>Reads the <c>productionOrders</c> list when the production tool group is on.</summary>
    /// <remarks>
    /// <para>Purpose: A consultation without production must not apply production rows, and the model is told so when it sends them.</para>
    /// <para>When to use: By <c>ReadEnvelope</c>.</para>
    /// <para>Expected outcome: The rows and their drop reasons. With production off, no rows, and one reason when the field is present.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="envelope">The reply object.</param>
    /// <param name="context">The match facts.</param>
    private static (ImmutableArray<ProductionEntry>, ImmutableArray<string>) ProductionOf(JsonObject envelope, ReplyContext context)
    {
        if (context.ProductionEnabled)
        {
            return ReplyProductionRows.Read(envelope["productionOrders"], context);
        }

        return envelope.ContainsKey("productionOrders") ? ([], ["productionOrders dropped: production tool group is disabled."]) : ([], []);
    }

    /// <summary>Reads the <c>campaignTarget</c> field.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts one two-character hex code, as the reference does. Whether the hex is a valid target is left to the step that applies it.</para>
    /// <para>When to use: By <c>ReadEnvelope</c>.</para>
    /// <para>Expected outcome: The trimmed code, or null when the field is absent, in a battle, or not shaped like a code. A present field that is unusable adds a reason to <paramref name="drops"/>, except in a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="envelope">The reply object.</param>
    /// <param name="context">The match facts, which say whether this is a battle.</param>
    /// <param name="drops">The list the drop reason is appended to.</param>
    private static string? CampaignTarget(JsonObject envelope, ReplyContext context, ImmutableArray<string>.Builder drops)
    {
        string? text = context.Tactical ? null : JsValues.Text(envelope["campaignTarget"]);
        string? code = text is not null && Briefings.MapCodes.HasCodeShape(ReplyJsonText.JsTrim(text)) ? ReplyJsonText.JsTrim(text) : null;
        if (envelope.ContainsKey("campaignTarget") && code is null)
        {
            drops.Add("campaignTarget dropped: expected one two-character hex code.");
        }

        return code;
    }

    /// <summary>Reads the <c>posture</c> field.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the posture name without regard to case or surrounding white space, and tells the model the valid names when it wrote something else.</para>
    /// <para>When to use: By <c>ReadEnvelope</c>.</para>
    /// <para>Expected outcome: The posture, or null when the field is absent, unknown, or this is a battle. A present field that is unusable adds a reason to <paramref name="drops"/>, except in a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="envelope">The reply object.</param>
    /// <param name="context">The match facts, which say whether this is a battle.</param>
    /// <param name="drops">The list the drop reason is appended to.</param>
    private static Posture? PostureOf(JsonObject envelope, ReplyContext context, ImmutableArray<string>.Builder drops)
    {
        if (context.Tactical)
        {
            return null;
        }

        string? text = JsValues.Text(envelope["posture"]);
        Posture? posture = text is null ? null : Postures.TryParse(ReplyJsonText.JsTrim(text).ToLowerInvariant());
        if (envelope.ContainsKey("posture") && posture is null)
        {
            drops.Add($"posture dropped: expected one of {PostureList}.");
        }

        return posture;
    }
}
