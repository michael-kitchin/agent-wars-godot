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

    /// <summary>The ordinal of the placeholder unit used for a dismissal that names no unit.</summary>
    /// <remarks>
    /// <para>Purpose: A text that names no unit still goes through the shared dismissal rule, so the phase and seat checks come first, as in the reference. A number no real unit has gives it an ID to ask about.</para>
    /// <para>When to use: By <c>Dismiss</c> when the unit text matches no unit.</para>
    /// <para>Expected outcome: The value 99999.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Runs one production row.</summary>
    /// <remarks>
    /// <para>Purpose: Sends each row kind to the code of the tool of that name, and names the action and subject for a reason. An unknown row kind is ignored.</para>
    /// <para>When to use: By <see cref="Apply"/>, once for each row.</para>
    /// <para>Expected outcome: The action name, the subject text (a unit or a hex code), and the refusal, which is null when the row was allowed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="row">The row as read.</param>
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

    /// <summary>Gets the hex code the model was shown for a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Reasons and tool arguments name a hex by its code, as the prompt did.</para>
    /// <para>When to use: By <see cref="Run"/> and <see cref="Arguments"/>.</para>
    /// <para>Expected outcome: The code of the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="hex">The hex.</param>
    private static string Code(ConsultWorkspace workspace, Geometry.HexCell hex) => workspace.View.Codes.Code(hex);

    /// <summary>Builds the argument object of a production tool call.</summary>
    /// <remarks>
    /// <para>Purpose: The tools take the arguments a model would send, so a row is turned into the same JSON.</para>
    /// <para>When to use: By <see cref="Run"/> for raise and build rows.</para>
    /// <para>Expected outcome: An object with the hex code, unit type and count, and an <c>action</c> field only when one is given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="hex">The hex to build or raise at.</param>
    /// <param name="unitType">The unit type text.</param>
    /// <param name="count">How many units.</param>
    /// <param name="action">The tool's action, or null for none.</param>
    private static JsonObject Arguments(ConsultWorkspace workspace, Geometry.HexCell hex, string unitType, int count, string? action)
    {
        var arguments = new JsonObject { ["hex"] = Code(workspace, hex), ["unitType"] = unitType, ["count"] = (double)count };
        if (action is not null)
        {
            arguments["action"] = action;
        }

        return arguments;
    }

    /// <summary>Reads the refusal out of a tool's answer.</summary>
    /// <remarks>
    /// <para>Purpose: The tools answer with a status and an error text, and a row needs only the error.</para>
    /// <para>When to use: By <see cref="Run"/> on each tool answer.</para>
    /// <para>Expected outcome: Null when the status is <c>ok</c>, else the error text, or <c>failed</c> when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answer">The tool's answer.</param>
    private static string? ErrorOf(JsonObject answer) =>
        answer["status"]?.GetValue<string>() == "ok" ? null : answer["error"] is { } error ? error.ToString() : "failed";

    /// <summary>Dismisses a mercenary for a commander.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the shared dismissal rule, and refuses a ship that has units aboard, which human seats must unload first.</para>
    /// <para>When to use: By <see cref="Run"/> for a dismiss row.</para>
    /// <para>Expected outcome: Null when the unit was dismissed and the workspace holds the new state, else the refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="unitText">The unit as written.</param>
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
