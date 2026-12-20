using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Reads a party's draft of orders from an exported beat.</summary>
/// <remarks>
/// <para>Purpose: The export stores orders in the reference's field names. The tests of the beat phases need them as the port's order types.</para>
/// <para>When to use: By the tests that play an exported beat.</para>
/// <para>Expected outcome: A draft with every order list filled and the exit flag.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for an id or a cell the port cannot read.</para>
/// </remarks>
internal static class ExportedBeatOrders
{
    /// <summary>Reads one draft.</summary>
    /// <remarks>
    /// <para>Purpose: Maps each order list of the draft.</para>
    /// <para>When to use: For each party of a beat.</para>
    /// <para>Expected outcome: The draft, or <see cref="BeatOrders.None"/> for a missing draft.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a bad value.</para>
    /// </remarks>
    /// <param name="draft">The draft, or a null or missing value.</param>
    public static BeatOrders Read(JsonElement? draft)
    {
        if (draft is not { ValueKind: JsonValueKind.Object } value)
        {
            return BeatOrders.None;
        }

        return new BeatOrders(
            [.. List(value, "movementOrders").Select(row => new BeatMove(Id(row, "unitId"), Cell(row, "toH3Index")))],
            [.. List(value, "rangedAttacks").Select(row => new BeatFire(Id(row, "unitId"), Cell(row, "targetH3Index")))],
            [.. List(value, "airStrikes").Select(row => new BeatStrike(Id(row, "unitId"), Cell(row, "targetH3Index"), Target(row)))],
            [.. List(value, "airDropOrders").Select(row => new BeatDrop(Id(row, "unitId"), Cell(row, "targetH3Index")))],
            [.. List(value, "ferryOrders").Select(row => new BeatFerry(Id(row, "unitId"), Cell(row, "destinationH3Index")))],
            [.. List(value, "embarkOrders").Select(row => new BeatEmbark(Id(row, "unitId"), Id(row, "navalUnitId")))],
            value.TryGetProperty("exitBattle", out JsonElement exit) && exit.ValueKind == JsonValueKind.True);
    }

    /// <summary>Lists the rows of one order list.</summary>
    /// <remarks>
    /// <para>Purpose: A draft may leave a list out.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The rows, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="draft">The draft.</param>
    /// <param name="name">The list's field.</param>
    /// <summary>The rows of an AI side's draft that the reference lost, in the order of their text.</summary>
    /// <remarks>
    /// <para>Purpose: What <see cref="AsElectronUsed"/> removes from every export: one air drop that the cleaning lost, and three ferries whose unit the sweep took for a strike. The tests that read every AI draft assert this list, so a changed rule or a changed export cannot slip by.</para>
    /// <para>When to use: By the tests that read AI drafts through <see cref="AsElectronUsed"/>.</para>
    /// <para>Expected outcome: Four rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IEnumerable<string> LostByElectron => FerriesLostByElectron.Concat(DropsLostByElectron);

    /// <summary>The three ferries that the reference lost, all in battles that a human leads.</summary>
    /// <remarks>
    /// <para>Purpose: The part of <see cref="LostByElectron"/> that the tests of human-led beats read.</para>
    /// <para>When to use: By the tests that read only human-led battles.</para>
    /// <para>Expected outcome: Three rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly string[] FerriesLostByElectron =
    [
        "tb-8130bffffffffff-1700000000152 opposing ferry a1-a3-s1",
        "tb-813e7ffffffffff-1700000000104 opposing ferry a1-a3-s1",
        "tb-813e7ffffffffff-1700000000104 opposing ferry a1-a3-s3",
    ];

    /// <summary>The one air drop that the reference lost, in a battle between two AI sides.</summary>
    /// <remarks>
    /// <para>Purpose: The part of <see cref="LostByElectron"/> that the test of AI-only beats reads.</para>
    /// <para>When to use: By the test that reads only battles between two AI sides.</para>
    /// <para>Expected outcome: One row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly string[] DropsLostByElectron = ["tb-81437ffffffffff-1700000000230 opposing drop a2-a2-s1"];

    /// <summary>Reads an AI side's draft as the reference's cleaning left it to be used.</summary>
    /// <remarks>
    /// <para>Purpose: The port keeps the air drops of an AI side and gives no automatic strike to a unit that the draft sends on a drop or a ferry. The reference lost every drop in its cleaning, and its sweep gave a strike to a ferrying unit, so the cleaned draft lost the ferry. The exported beats were played with that input, so the port is given it too: the drops are removed, and a ferry is removed when the reference's cleaned draft has a strike by that unit and the draft itself has none.</para>
    /// <para>When to use: Wherever the draft of an AI side, the opposing one or either of a battle between two AI sides, is read from an export. Never for a human's orders.</para>
    /// <para>Expected outcome: The draft with those rows removed. Each removed row is added to <paramref name="changes"/> as the battle, the side, the kind and the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle's id, for the list.</param>
    /// <param name="answer">The exported answer of the beat.</param>
    /// <param name="side">The key of the side in the answer's orders.</param>
    /// <param name="changes">Where each removed row is named.</param>
    public static BeatOrders AsElectronUsed(string battle, JsonElement answer, string side, ICollection<string> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        JsonElement draft = answer.GetProperty("orders").GetProperty(side);
        BeatOrders orders = Read(draft);
        HashSet<SubUnitId> keptStrikes = answer.TryGetProperty("kept", out JsonElement kept) && kept.TryGetProperty(side, out JsonElement keptSide) && keptSide.ValueKind == JsonValueKind.Object
            ? [.. Read(keptSide).Strikes.Select(row => row.Unit)]
            : [];
        HashSet<SubUnitId> striking = [.. orders.Strikes.Select(row => row.Unit)];
        foreach (BeatDrop drop in orders.Drops)
        {
            changes.Add($"{battle} {side} drop {drop.Unit}");
        }

        BeatFerry[] lost = [.. orders.Ferries.Where(row => keptStrikes.Contains(row.Unit) && !striking.Contains(row.Unit))];
        foreach (BeatFerry ferry in lost)
        {
            changes.Add($"{battle} {side} ferry {ferry.Unit}");
        }

        return orders with { Drops = [], Ferries = [.. orders.Ferries.Except(lost)] };
    }

    private static JsonElement[] List(JsonElement draft, string name) =>
        draft.TryGetProperty(name, out JsonElement rows) && rows.ValueKind == JsonValueKind.Array ? [.. rows.EnumerateArray()] : [];

    /// <summary>Reads a sub-unit id from a row.</summary>
    /// <remarks>
    /// <para>Purpose: Short access.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The id.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a bad id.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="name">The field.</param>
    private static SubUnitId Id(JsonElement row, string name) =>
        SubUnitId.TryParse(row.GetProperty(name).GetString()) ?? throw new InvalidDataException("Bad sub-unit in " + name);

    /// <summary>Reads a cell from a row.</summary>
    /// <remarks>
    /// <para>Purpose: Short access.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The cell.</para>
    /// <para>Exceptions: <see cref="FormatException"/> for a bad cell.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="name">The field.</param>
    private static HexCell Cell(JsonElement row, string name) => HexCell.Parse(row.GetProperty(name).GetString() ?? string.Empty);

    /// <summary>Reads the target type of a strike.</summary>
    /// <remarks>
    /// <para>Purpose: A strike names units, urban, airport or seaport.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The target type; units when the row has none.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown name.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static StrikeTarget Target(JsonElement row) =>
        row.TryGetProperty("targetType", out JsonElement name) ? Enum.Parse<StrikeTarget>(name.GetString() ?? "units", true) : StrikeTarget.Units;
}
