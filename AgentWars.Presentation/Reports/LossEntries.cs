using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Reports;

/// <summary>Names the units of a line, and collapses a crowded type into a count.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>splitLossEntries</c> and its constants. A loss line and the list of opponents under a ranged aim collapse a type of more than three units to one token.</para>
/// <para>When to use: By every line that lists units.</para>
/// <para>Expected outcome: The split of the units into names and counts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LossEntries
{
    /// <summary>The most units of one type that a line still names one by one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>LOSS_TYPE_NAME_LIST_MAX</c>.</para>
    /// <para>When to use: By <see cref="Split"/> and by tests.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int NameListMax = 3;

    /// <summary>The order of the types on a line.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>LOSS_GROUP_ORDER</c>.</para>
    /// <para>When to use: To sort units and to order collapsed groups.</para>
    /// <para>Expected outcome: Naval, air, armor, infantry, then missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<UnitType> GroupOrder { get; } = [UnitType.Naval, UnitType.Air, UnitType.Armor, UnitType.Infantry, UnitType.Missile];

    /// <summary>Gives the plural-free word of a type.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>UNIT_GROUP_LABEL_BY_TYPE</c>.</para>
    /// <para>When to use: After a count, such as <c>6 Armored</c>.</para>
    /// <para>Expected outcome: Naval, Air, Armored, Infantry or Missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type.</param>
    public static string Label(UnitType type) => type switch
    {
        UnitType.Naval => "Naval",
        UnitType.Air => "Air",
        UnitType.Armor => "Armored",
        UnitType.Infantry => "Infantry",
        _ => "Missile",
    };

    /// <summary>Gives the rank of a type in <see cref="GroupOrder"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>groupRank</c>, so units of a type cluster before any type collapses.</para>
    /// <para>When to use: To sort the units of one side.</para>
    /// <para>Expected outcome: The index in the order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type.</param>
    public static int Rank(UnitType type)
    {
        int index = GroupOrder.IndexOf(type);
        return index < 0 ? GroupOrder.Length : index;
    }

    /// <summary>Writes the token of a collapsed type.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatCollapsedTypeCount</c>.</para>
    /// <para>When to use: By <see cref="Split"/>.</para>
    /// <para>Expected outcome: A count, <c>x</c> and the label, such as <c>4x Infantry</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The count.</param>
    /// <param name="type">The type.</param>
    public static string Collapsed(int count, UnitType type) => string.Create(CultureInfo.InvariantCulture, $"{count}x {Label(type)}");

    /// <summary>Splits units into the ones that stay named and the types that collapse.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>splitLossEntries</c>.</para>
    /// <para>When to use: For the units of one line.</para>
    /// <para>Expected outcome: Units of a type with at most <see cref="NameListMax"/> units stay named in input order, and each other type becomes one group.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="units">The units of the line.</param>
    public static LossEntrySplit Split(IEnumerable<LossUnit> units)
    {
        ArgumentNullException.ThrowIfNull(units);
        ImmutableArray<LossUnit> all = [.. units];
        Dictionary<UnitType, int> counts = all.GroupBy(unit => unit.Type).ToDictionary(group => group.Key, group => group.Count());
        ImmutableArray<LossUnit> named = [.. all.Where(unit => counts[unit.Type] <= NameListMax)];
        ImmutableArray<LossGroup> groups =
        [
            .. GroupOrder.Where(type => counts.GetValueOrDefault(type) > NameListMax).Select(type => new LossGroup(type, counts[type], Collapsed(counts[type], type))),
        ];
        return new LossEntrySplit(named, groups);
    }
}
