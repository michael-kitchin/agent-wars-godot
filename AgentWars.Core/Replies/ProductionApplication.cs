using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Applies the <c>productionOrders</c> rows of a reply: queues, raises, rehires and dismissals.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>applyProductionOrdersFromEnvelope</c>. Each row runs the same code as the tool of that name, so a row has the same checks and the same texts. A dismissal is the commander's, which also refuses a ship with units aboard.</para>
/// <para>When to use: By <see cref="ReplyApplication.ApplyRows"/>, when the production group is on.</para>
/// <para>Expected outcome: The workspace holds the changes of the rows that were allowed. A refused row gives a reason that names the action and what it was for.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ProductionApplication
{
    /// <summary>The refusal for a ship that carries units.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text. Human seats unload first, so only a commander gets it.</para>
    /// <para>When to use: When a commander tries to dismiss a mercenary ship with units aboard.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ShipCargo = "A ship with units aboard cannot be fired. Unload it first.";

    private const int MissingOrdinal = 99999;

    /// <summary>Applies the rows.</summary>
    /// <remarks>
    /// <para>Purpose: Rows run in order, and a refused row does not stop the rest.</para>
    /// <para>When to use: Once for each reply.</para>
    /// <para>Expected outcome: The number applied and the reasons for the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="rows">The rows as read.</param>
    public static (int Applied, ImmutableArray<string> Reasons) Apply(ConsultWorkspace workspace, ImmutableArray<ProductionEntry> rows)
    {
        int applied = 0;
        ImmutableArray<string>.Builder reasons = ImmutableArray.CreateBuilder<string>();
        foreach (ProductionEntry row in rows.IsDefault ? [] : rows)
        {
            (string action, string subject, string? refusal) = Run(workspace, row);
            if (refusal is null)
            {
                applied++;
            }
            else
            {
                reasons.Add($"production {action} @ {subject}: {refusal}");
            }
        }

        return (applied, reasons.ToImmutable());
    }

    private static (string Action, string Subject, string? Refusal) Run(ConsultWorkspace workspace, ProductionEntry row)
    {
        switch (row)
        {
            case ProductionEntry.Dismiss dismiss:
                return ("dismiss_mercenary", dismiss.Unit, Dismiss(workspace, dismiss.Unit));
            case ProductionEntry.Rehire rehire:
                return ("rehire_mercenary", rehire.Unit, ErrorOf(MercenaryTools.HireMercenaries(new JsonObject { ["action"] = "rehire", ["unitId"] = rehire.Unit }, workspace)));
            case ProductionEntry.RaiseMercenaries raise:
                return ("raise_mercenaries", Code(workspace, raise.Hex), ErrorOf(MercenaryTools.HireMercenaries(Arguments(workspace, raise.Hex, StoredText.Of(raise.Type), raise.Count, "raise"), workspace)));
            case ProductionEntry.BuildOrder build:
                return ("set_build_queue", Code(workspace, build.Hex), ErrorOf(ProductionTools.SetBuildQueue(Arguments(workspace, build.Hex, build.Item, build.Count, null), workspace)));
            default:
                return ("unknown", string.Empty, null);
        }
    }

    private static string Code(ConsultWorkspace workspace, Geometry.HexCell hex) => workspace.View.Codes.Code(hex);

    private static JsonObject Arguments(ConsultWorkspace workspace, Geometry.HexCell hex, string unitType, int count, string? action)
    {
        var arguments = new JsonObject { ["hex"] = Code(workspace, hex), ["unitType"] = unitType, ["count"] = (double)count };
        if (action is not null)
        {
            arguments["action"] = action;
        }

        return arguments;
    }

    private static string? ErrorOf(JsonObject answer) =>
        answer["status"]?.GetValue<string>() == "ok" ? null : answer["error"] is { } error ? error.ToString() : "failed";

    private static string? Dismiss(ConsultWorkspace workspace, string unitText)
    {
        string? refusal = null;
        workspace.TryApply(state =>
        {
            // A text that names no unit still goes through the shared rule, so the phase and seat checks come first, as in the reference.
            UnitId id = RowUnits.Find(state, unitText)?.Id ?? new UnitId(state.Seats.First(seat => seat.Id == workspace.Seat).Code, UnitType.Infantry, MissingOrdinal);
            DismissResult result = Dismissal.Dismiss(workspace.Map, state, workspace.Seat, id);
            bool loaded = Cargo.Passengers(state, id).Length > 0;
            if (loaded && (result.Refusal is null || result.Refusal == Dismissal.Knockout))
            {
                refusal = ShipCargo;
                return state;
            }

            refusal = result.Refusal;
            return result.State;
        });
        return refusal;
    }
}
