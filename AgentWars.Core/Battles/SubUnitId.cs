using System.Globalization;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles;

/// <summary>The identity of one sub-unit of a battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>formatTacticalSubUnitId</c>: the parent's id, <c>-s</c> and a slot from 1. A sub-unit is named by its parent and its slot, so a parent keeps its sub-units' order.</para>
/// <para>When to use: In the sub-units of a battle and in the orders that name them.</para>
/// <para>Expected outcome: Text such as <c>h1-i2-s3</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Parent">The strategic unit that the sub-unit belongs to.</param>
/// <param name="Slot">The slot, from 1.</param>
public readonly record struct SubUnitId(UnitId Parent, int Slot) : IComparable<SubUnitId>
{
    /// <summary>Reads a sub-unit id from text.</summary>
    /// <remarks>
    /// <para>Purpose: Turns text from a file or a reply into an id without throwing.</para>
    /// <para>When to use: When the text is untrusted.</para>
    /// <para>Expected outcome: The id, or null for text that is not exactly what <see cref="ToString"/> gives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    public static SubUnitId? TryParse(string? text)
    {
        int split = text?.LastIndexOf("-s", StringComparison.Ordinal) ?? -1;
        if (text is null || split < 0 || UnitId.TryParse(text[..split]) is not { } parent
            || !int.TryParse(text.AsSpan(split + 2), NumberStyles.None, CultureInfo.InvariantCulture, out int slot) || slot < 1)
        {
            return null;
        }

        var id = new SubUnitId(parent, slot);
        return string.Equals(id.ToString(), text, StringComparison.Ordinal) ? id : null;
    }

    /// <summary>Orders sub-units by parent, then by slot.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a sorted collection hold sub-ids in the reference's order.</para>
    /// <para>When to use: Through <see cref="IComparable{T}"/>.</para>
    /// <para>Expected outcome: Negative, zero or positive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The id to compare with.</param>
    int IComparable<SubUnitId>.CompareTo(SubUnitId other) => Compare(this, other);

    /// <summary>Compares two sub-unit ids part by part.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the one order that the interface and the four operators share.</para>
    /// <para>When to use: By the comparison members of this type.</para>
    /// <para>Expected outcome: A negative, zero or positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left ID.</param>
    /// <param name="right">The right ID.</param>
    private static int Compare(SubUnitId left, SubUnitId right)
    {
        int byParent = Comparer<UnitId>.Default.Compare(left.Parent, right.Parent);
        return byParent != 0 ? byParent : left.Slot.CompareTo(right.Slot);
    }

    /// <summary>Tells whether one id orders before another.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison operator that the analyzer asks for.</para>
    /// <para>When to use: In a comparison of two ids.</para>
    /// <para>Expected outcome: The result of the shared order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left id.</param>
    /// <param name="right">The right id.</param>
    public static bool operator <(SubUnitId left, SubUnitId right) => Compare(left, right) < 0;

    /// <summary>Tells whether one id orders after another.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison operator that the analyzer asks for.</para>
    /// <para>When to use: In a comparison of two ids.</para>
    /// <para>Expected outcome: The result of the shared order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left id.</param>
    /// <param name="right">The right id.</param>
    public static bool operator >(SubUnitId left, SubUnitId right) => Compare(left, right) > 0;

    /// <summary>Tells whether one id orders before or equal to another.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison operator that the analyzer asks for.</para>
    /// <para>When to use: In a comparison of two ids.</para>
    /// <para>Expected outcome: The result of the shared order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left id.</param>
    /// <param name="right">The right id.</param>
    public static bool operator <=(SubUnitId left, SubUnitId right) => Compare(left, right) <= 0;

    /// <summary>Tells whether one id orders after or equal to another.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison operator that the analyzer asks for.</para>
    /// <para>When to use: In a comparison of two ids.</para>
    /// <para>Expected outcome: The result of the shared order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left id.</param>
    /// <param name="right">The right id.</param>
    public static bool operator >=(SubUnitId left, SubUnitId right) => Compare(left, right) >= 0;

    /// <summary>Gives the id's text.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text, used in files, prompts and orders.</para>
    /// <para>When to use: When the id is written.</para>
    /// <para>Expected outcome: Text such as <c>h1-i2-s3</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Parent}-s{Slot}");
}
