using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Losses;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Notes;

/// <summary>Writes the loss lines of one turn in Recent Turn Notes.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>recentTurnLossLines.ts</c>: groups the losses of a turn by victim, side responsible, cause and hex, sorts the groups, caps them and writes one line for each.</para>
/// <para>When to use: By the Recent Turn Notes section, once for each turn block.</para>
/// <para>Expected outcome: The lines, with the same grouping, order and words as the reference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class RecentTurnLossLines
{
    /// <summary>The most loss groups that a turn other than the latest shows.</summary>
    public const int GroupLinesMax = 12;

    /// <summary>The cause label of a unit a tactical battle destroyed.</summary>
    public const string BattleCauseLabel = "Battle";

    /// <summary>The legend under the section heading.</summary>
    public const string Legend = "Loss lines are game records, not claims by any side. \"by\" names the side whose units or actions destroyed the units listed, and the closing \"(by ...)\" counts the units that fought them. \"you\" is your own side, \"Neutral\" is the Neutral side, and every other side is named by its code, which is the Code column of the Sides table and the prefix of its unit ids, followed by its home region in parentheses. \"no side responsible\" means no other side caused the loss. \"by unknown side\" means the game could not tell, or the loss was recorded before the game kept that detail. A \"Return fire\" line means the destroyed units attacked first and were hit by the answering fire, so it is not an attack by the side named. In a battle, that includes an air drop that anti-air shoots down. A \"Melee attack\" line means units of both sides were in the same hex or cell, where they fight every turn or beat whichever side moved there.";

    /// <summary>The sentence that follows the legend when a battle line is shown.</summary>
    public const string BattleLegend = "A \"Battle\" line lists units destroyed in a tactical battle fought that turn, credited to the other side in that battle. It has no closing count. A battle starts on its own when units of two sides are in the same hex, and the line does not say which side fired first.";

    /// <summary>The most units whose IDs one loss line lists.</summary>
    /// <remarks>
    /// <para>Purpose: Beyond this count the line shows counts by type instead of a long list of IDs.</para>
    /// <para>When to use: By Entries.</para>
    /// <para>Expected outcome: The number 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int EntryListMax = 5;
    /// <summary>The number of loss causes that have a label.</summary>
    /// <remarks>
    /// <para>Purpose: Doubles as the cause number of battle losses, which have no entry in CauseLabels.</para>
    /// <para>When to use: By the grouping of losses and by Line.</para>
    /// <para>Expected outcome: The number 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int CauseCount = 6;

    /// <summary>The labels of the loss causes, indexed by cause number.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the words of the cause part of a loss line.</para>
    /// <para>When to use: By Line.</para>
    /// <para>Expected outcome: Six labels, from "Ranged attack" to "Other losses".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<string> CauseLabels = ["Ranged attack", "Melee attack", "Return fire", "Air strike", "Missile strike", "Other losses"];
    /// <summary>The order in which unit types are counted in a text.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the counts of a loss line come out in one fixed order.</para>
    /// <para>When to use: By TypeTotals.</para>
    /// <para>Expected outcome: Naval, air, armor, infantry, missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<UnitType> GroupOrder = [UnitType.Naval, UnitType.Air, UnitType.Armor, UnitType.Infantry, UnitType.Missile];

    /// <summary>One group of losses that share a line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's LossGroup.</para>
    /// <para>When to use: Inside this class.</para>
    /// <para>Expected outcome: The units of one line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed record LossGroup(Owner? Victim, int Kind, ImmutableArray<Owner> Sides, int Cause, string Hex, List<LostUnit> Units);

    /// <summary>Writes the loss lines of one turn.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's buildRecentTurnLossLines.</para>
    /// <para>When to use: By the Recent Turn Notes section.</para>
    /// <para>Expected outcome: The lines, empty when nothing was lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="naming">The names and order of the sides.</param>
    /// <param name="turn">The losses of the turn.</param>
    /// <param name="maxGroupLines">The cap, or null for no cap.</param>
    public static List<string> Build(LossNaming naming, CombatRecordTurn turn, int? maxGroupLines)
    {
        ArgumentNullException.ThrowIfNull(naming);
        ArgumentNullException.ThrowIfNull(turn);
        List<LossGroup> sorted = Sort(Group(naming, turn), naming);
        List<LossGroup> capped = maxGroupLines is { } cap && sorted.Count > cap ? Cap(sorted, cap, naming) : sorted;
        List<string> lines = [];
        Owner? current = null;
        bool started = false;
        foreach (LossGroup group in capped)
        {
            if (!started || group.Victim != current)
            {
                lines.Add(Header(group.Victim, naming));
                current = group.Victim;
                started = true;
            }

            lines.Add(Line(group, naming));
        }

        int dropped = sorted.Count - capped.Count;
        if (dropped == 1)
        {
            lines.Add("- 1 more loss group on this turn is not listed.");
        }
        else if (dropped > 1)
        {
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"- {dropped} more loss groups on this turn are not listed."));
        }

        return lines;
    }

    /// <summary>Writes the units of a line as ids or as counts.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's formatLossEntriesForPrompt: ids when five or fewer all have one, otherwise counts by type.</para>
    /// <para>When to use: By Line.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The lost units.</param>
    public static string Entries(IReadOnlyList<LostUnit> units)
    {
        ArgumentNullException.ThrowIfNull(units);
        if (units.Count == 0)
        {
            return string.Empty;
        }

        if (units.Count <= EntryListMax && units.All(unit => unit.Unit is not null))
        {
            return string.Join(", ", units.Select(unit => unit.Unit is { } id ? TacticalLossIds.TextOf(id) : string.Empty));
        }

        return TypeTotals(units.Select(unit => unit.Type));
    }

    /// <summary>Writes counts of units by type.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's formatGroupedTypeTotals, with the thousands separator of <c>toLocaleString</c>.</para>
    /// <para>When to use: By Entries and for the killers of a line.</para>
    /// <para>Expected outcome: Text such as <c>2 Armored, 1 Infantry</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="types">The type of each unit.</param>
    public static string TypeTotals(IEnumerable<UnitType> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        UnitType[] all = [.. types];
        return string.Join(", ", GroupOrder.Select(type => (Count: all.Count(found => found == type), Type: type)).Where(row => row.Count > 0).Select(row => $"{row.Count.ToString("N0", CultureInfo.InvariantCulture)} {GroupLabel(row.Type)}"));
    }

    /// <summary>Gives the group label of a type.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's UNIT_GROUP_LABEL_BY_TYPE.</para>
    /// <para>When to use: By TypeTotals.</para>
    /// <para>Expected outcome: The label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type.</param>
    private static string GroupLabel(UnitType type) => type switch
    {
        UnitType.Naval => "Naval",
        UnitType.Air => "Air",
        UnitType.Armor => "Armored",
        UnitType.Infantry => "Infantry",
        _ => "Missile",
    };

    /// <summary>Gives the key that tells the kind of responsibility.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's responsibleKeyOf: kind 0 for sides, 1 for none, 2 for unknown.</para>
    /// <para>When to use: By Group.</para>
    /// <para>Expected outcome: The kind and the sorted sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The lost unit.</param>
    /// <param name="naming">The names and order of the sides.</param>
    private static (int Kind, ImmutableArray<Owner> Sides) Responsible(LostUnit unit, LossNaming naming)
    {
        if (unit.Attribution?.Responsible is not { } ids)
        {
            return (2, []);
        }

        if (ids.IsEmpty)
        {
            return (1, []);
        }

        List<Owner> sides = [.. ids.Distinct()];
        sides.Sort(naming.Compare);
        return (0, [.. sides]);
    }

    /// <summary>Writes the responsible part of a line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's responsibleText.</para>
    /// <para>When to use: By Line and by the group sort.</para>
    /// <para>Expected outcome: Text such as <c>by a2 (Northern France)</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="group">The group.</param>
    /// <param name="naming">The names and order of the sides.</param>
    private static string ResponsibleText(LossGroup group, LossNaming naming)
    {
        if (group.Kind == 2)
        {
            return "by unknown side";
        }

        if (group.Kind == 1)
        {
            return "no side responsible";
        }

        string[] names = [.. group.Sides.Select(naming.ResponsibleName)];
        if (names.Any(name => name.Contains(" (", StringComparison.Ordinal)) || names.Length == 2)
        {
            return $"by {string.Join(" and ", names)}";
        }

        return names.Length == 1 ? $"by {names[0]}" : $"by {string.Join(", ", names[..^1])}, and {names[^1]}";
    }

    /// <summary>Groups the losses of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's groupLosses, in insertion order.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="naming">The names and order of the sides.</param>
    /// <param name="turn">The losses of the turn.</param>
    private static List<LossGroup> Group(LossNaming naming, CombatRecordTurn turn)
    {
        Dictionary<string, LossGroup> byKey = [];
        List<LossGroup> groups = [];
        void Add(LostUnit unit, Owner? victim, int cause)
        {
            (int kind, ImmutableArray<Owner> sides) = Responsible(unit, naming);
            string hex = unit.Attribution?.LossHex is { } cell ? naming.HexCodeFor(cell) ?? string.Empty : string.Empty;
            string key = string.Join('|', victim is { } owner ? OwnerKey(owner) : "\0unknown", kind, string.Join(',', sides.Select(OwnerKey)), cause, hex);
            if (byKey.TryGetValue(key, out LossGroup? existing))
            {
                existing.Units.Add(unit);
                return;
            }

            LossGroup created = new(victim, kind, sides, cause, hex, [unit]);
            byKey[key] = created;
            groups.Add(created);
        }

        for (int cause = 0; cause < LossBuckets.All.Length; cause++)
        {
            LossBucket bucket = LossBuckets.All[cause];
            foreach (LostUnit unit in turn.OwnLosses.Of(bucket))
            {
                Add(unit, naming.Own, cause);
            }

            foreach (LostUnit unit in turn.OtherLosses.Of(bucket))
            {
                Add(unit, unit.Attribution?.Owner, cause);
            }
        }

        foreach (LostUnit unit in turn.BattleLosses)
        {
            Add(unit, unit.Attribution?.Owner, CauseCount);
        }

        return groups;
    }

    /// <summary>Gives a text key for a side.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the key that groups losses.</para>
    /// <para>When to use: By Group.</para>
    /// <para>Expected outcome: A text that differs for each side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The side.</param>
    private static string OwnerKey(Owner owner) => owner.Seat?.ToString() ?? "neutral";

    /// <summary>Sorts the groups.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sortGroups: own losses first, other sides next, unknown owners last. The sort is stable, as the reference's is.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The sorted groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groups">The groups.</param>
    /// <param name="naming">The names and order of the sides.</param>
    private static List<LossGroup> Sort(List<LossGroup> groups, LossNaming naming)
    {
        int Section(Owner? owner) => owner is null ? 2 : owner == naming.Own ? 0 : 1;
        int Order(LossGroup left, LossGroup right)
        {
            int bySection = Section(left.Victim) - Section(right.Victim);
            if (bySection != 0)
            {
                return bySection;
            }

            if (left.Victim != right.Victim && left.Victim is { } leftVictim && right.Victim is { } rightVictim)
            {
                return naming.Compare(leftVictim, rightVictim);
            }

            return CompareGroups(left, right, naming);
        }

        return [.. groups.Select((group, index) => (group, index)).OrderBy(row => row, Comparer<(LossGroup Group, int Index)>.Create((a, b) => Order(a.Group, b.Group) is var result and not 0 ? result : a.Index.CompareTo(b.Index))).Select(row => row.group)];
    }

    /// <summary>Compares two groups of the same victim.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's compareGroups.</para>
    /// <para>When to use: By Sort.</para>
    /// <para>Expected outcome: A sign.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first group.</param>
    /// <param name="right">The second group.</param>
    /// <param name="naming">The names and order of the sides.</param>
    private static int CompareGroups(LossGroup left, LossGroup right, LossNaming naming)
    {
        int byKind = left.Kind - right.Kind;
        if (byKind != 0)
        {
            return byKind;
        }

        if (left.Kind == 0)
        {
            int byFirst = naming.Compare(left.Sides[0], right.Sides[0]);
            if (byFirst != 0)
            {
                return byFirst;
            }

            int byCount = left.Sides.Length - right.Sides.Length;
            if (byCount != 0)
            {
                return byCount;
            }

            int byNames = ReferenceOrder.Compare(ResponsibleText(left, naming), ResponsibleText(right, naming));
            if (byNames != 0)
            {
                return byNames;
            }
        }

        if (left.Cause != right.Cause)
        {
            return left.Cause - right.Cause;
        }

        if (string.Equals(left.Hex, right.Hex, StringComparison.Ordinal))
        {
            return 0;
        }

        if (left.Hex.Length == 0)
        {
            return 1;
        }

        return right.Hex.Length == 0 ? -1 : ReferenceOrder.Compare(left.Hex, right.Hex);
    }

    /// <summary>Keeps the groups that involve the reader first, up to the cap.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's capGroups.</para>
    /// <para>When to use: By Build, when there are more groups than the cap.</para>
    /// <para>Expected outcome: The kept groups in sorted order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sorted">The sorted groups.</param>
    /// <param name="cap">The cap.</param>
    /// <param name="naming">The names and order of the sides.</param>
    private static List<LossGroup> Cap(List<LossGroup> sorted, int cap, LossNaming naming)
    {
        HashSet<LossGroup> chosen = [];
        foreach (LossGroup group in sorted.Where(group => group.Victim == naming.Own || group.Sides.Contains(naming.Own)))
        {
            if (chosen.Count < cap)
            {
                chosen.Add(group);
            }
        }

        foreach (LossGroup group in sorted)
        {
            if (chosen.Count < cap)
            {
                chosen.Add(group);
            }
        }

        return [.. sorted.Where(chosen.Contains)];
    }

    /// <summary>Writes the header of a victim.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's headerFor.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The header line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="victim">The victim, or null when unknown.</param>
    /// <param name="naming">The names and order of the sides.</param>
    private static string Header(Owner? victim, LossNaming naming) => victim is not { } owner ? "- Losses of other sides:" : owner == naming.Own ? "- Your Losses:" : $"- Losses of {naming.Label(owner)}:";

    /// <summary>Writes the line of one group.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's lineFor.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="group">The group.</param>
    /// <param name="naming">The names and order of the sides.</param>
    private static string Line(LossGroup group, LossNaming naming)
    {
        Dictionary<UnitId, UnitType> killers = [];
        foreach (LossKiller killer in group.Units.SelectMany(unit => unit.Attribution?.Killers ?? []))
        {
            killers[killer.Unit] = killer.Type;
        }

        string hex = group.Hex.Length > 0 ? $" at {group.Hex}" : string.Empty;
        string by = killers.Count > 0 ? $" (by {TypeTotals(killers.Values)})" : string.Empty;
        string label = group.Cause < CauseCount ? CauseLabels[group.Cause] : BattleCauseLabel;
        string? note = group.Cause switch
        {
            2 => "the destroyed units attacked first",
            1 => "units of both sides were in the same hex or cell",
            _ => null,
        };
        string cause = note is null ? label : $"{label} ({note})";
        return $"  - {ResponsibleText(group, naming)}, {cause}{hex}: {Entries(group.Units)}{by}";
    }
}
