using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles;

/// <summary>Writes the line that names the units a battle destroyed.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>destroyedInBattleLine</c>: the sentence of the strategic update, with more than three of one type collapsed into a count.</para>
/// <para>When to use: When a finished battle is reported.</para>
/// <para>Expected outcome: Plain strings and filtered lists.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DestroyedInBattleLine
{
    /// <summary>The most victims of one type that are still named.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>LOSS_TYPE_NAME_LIST_MAX</c>.</para>
    /// <para>When to use: When a line is formatted.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int NameListMax = 3;

    /// <summary>The order in which collapsed types follow the named units.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's group order.</para>
    /// <para>When to use: When a line is formatted.</para>
    /// <para>Expected outcome: Naval, air, armor, infantry, missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly UnitType[] GroupOrder = [UnitType.Naval, UnitType.Air, UnitType.Armor, UnitType.Infantry, UnitType.Missile];

    /// <summary>Keeps the units a viewer may be told about.</summary>
    /// <remarks>
    /// <para>Purpose: With no viewer every unit is kept. A seat keeps its own units and those of others on hexes that it saw.</para>
    /// <para>When to use: Before a line is formatted for a seat.</para>
    /// <para>Expected outcome: The kept units, in order.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="units">The destroyed parents.</param>
    /// <param name="viewer">The viewing seat, or null for all sides.</param>
    /// <param name="visible">The hexes the viewer sees.</param>
    public static IReadOnlyList<DestroyedBattleParent> Visible(IEnumerable<DestroyedBattleParent> units, SeatId? viewer, ISet<HexCell> visible)
    {
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(visible);
        return viewer is not { } seat ? [.. units] : [.. units.Where(unit => unit.Owner == Owner.Of(seat) || visible.Contains(unit.Hex))];
    }

    /// <summary>Writes the sentence for a list of destroyed units.</summary>
    /// <remarks>
    /// <para>Purpose: Names up to three of a type and collapses more into <c>4x Infantry</c>.</para>
    /// <para>When to use: For each owner's list.</para>
    /// <para>Expected outcome: The names then the collapsed groups, joined by commas, ending in "destroyed in battle.". Empty for an empty list.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="units">The destroyed parents.</param>
    public static string Format(IReadOnlyList<DestroyedBattleParent> units)
    {
        ArgumentNullException.ThrowIfNull(units);
        if (units.Count == 0)
        {
            return string.Empty;
        }

        return Sentence([.. units.Select(unit => (unit.Unit.Type, unit.DisplayName))]);
    }

    /// <summary>Writes one sentence for each owner that lost units, from what a client was told.</summary>
    /// <remarks>
    /// <para>Purpose: The owner by owner sentences for a client that holds <see cref="DestroyedBattleUnit"/> rows.</para>
    /// <para>When to use: When a client files a finished battle in its turn report.</para>
    /// <para>Expected outcome: A sentence for each owner, in the order the owners first appear.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="units">The destroyed units.</param>
    public static IReadOnlyList<(Owner Owner, string Line)> ByOwner(IEnumerable<DestroyedBattleUnit> units)
    {
        ArgumentNullException.ThrowIfNull(units);
        return [.. units.GroupBy(unit => unit.Owner).Select(group => (group.Key, Sentence([.. group.Select(unit => (unit.Type, unit.Name))]))).Where(row => row.Item2.Length > 0)];
    }

    /// <summary>Joins the names and the collapsed groups into the sentence.</summary>
    /// <remarks>
    /// <para>Purpose: The one formatter that both kinds of list share.</para>
    /// <para>When to use: By the public formatters, with a non-empty list.</para>
    /// <para>Expected outcome: The sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The type and name of each unit.</param>
    private static string Sentence(IReadOnlyList<(UnitType Type, string Name)> units)
    {
        Dictionary<UnitType, int> counts = units.GroupBy(unit => unit.Type).ToDictionary(group => group.Key, group => group.Count());
        List<string> parts = [.. units.Where(unit => counts[unit.Type] <= NameListMax).Select(unit => unit.Name)];
        parts.AddRange(GroupOrder.Where(type => counts.GetValueOrDefault(type) > NameListMax).Select(type => $"{counts[type].ToString(System.Globalization.CultureInfo.InvariantCulture)}x {Label(type)}"));
        return $"{string.Join(", ", parts)} destroyed in battle.";
    }

    /// <summary>Writes one sentence for each owner that lost units.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>destroyedInBattleLinesByOwner</c>.</para>
    /// <para>When to use: When a finished battle is reported to each side.</para>
    /// <para>Expected outcome: A sentence for each owner, in the order the owners first appear.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="units">The destroyed parents.</param>
    public static IReadOnlyList<(Owner Owner, string Line)> ByOwner(IEnumerable<DestroyedBattleParent> units)
    {
        ArgumentNullException.ThrowIfNull(units);
        return [.. units.GroupBy(unit => unit.Owner).Select(group => (group.Key, Format([.. group]))).Where(row => row.Item2.Length > 0)];
    }

    /// <summary>Gives the plural-free label of a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>UNIT_GROUP_LABEL_BY_TYPE</c>.</para>
    /// <para>When to use: When a type is collapsed.</para>
    /// <para>Expected outcome: Naval, Air, Armored, Infantry or Missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    private static string Label(UnitType type) => type == UnitType.Armor ? "Armored" : type.ToString();
}
