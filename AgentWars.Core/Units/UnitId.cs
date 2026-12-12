using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Units;

/// <summary>The ID of a unit, such as <c>h1-i1</c>.</summary>
/// <remarks>
/// <para>Purpose: Names a unit by the side that formed it, its type and its number among units of that type. The ID never changes, so after a knockout the unit's owner is no longer the side in its ID.</para>
/// <para>When to use: Make one when a unit is formed, and parse text from outside with <see cref="TryParse"/>.</para>
/// <para>Expected outcome: A value that prints as the side code, a hyphen, the type letter and the ordinal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Side">The code of the side that formed the unit.</param>
/// <param name="Type">The unit type.</param>
/// <param name="Ordinal">The number among units of the side and type, from 1.</param>
public readonly record struct UnitId(SideCode Side, UnitType Type, int Ordinal) : IComparable<UnitId>
{
    /// <summary>The ordinal of the unit, which must be positive.</summary>
    /// <remarks>
    /// <para>Purpose: Rejects a zero or negative ordinal when the ID is made.</para>
    /// <para>When to use: Read it as an ordinary property.</para>
    /// <para>Expected outcome: The ordinal given to the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Ordinal { get; } = Ordinal >= 1 ? Ordinal : throw new ArgumentOutOfRangeException(nameof(Ordinal), Ordinal, "An ordinal starts at 1.");

    /// <summary>Gives the ID letter of a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's letters, <c>i t n a m</c>.</para>
    /// <para>When to use: When printing or ordering IDs.</para>
    /// <para>Expected outcome: One lower-case letter.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <exception cref="ArgumentOutOfRangeException">The type is not one of the five.</exception>
    public static char LetterOf(UnitType type) => type switch
    {
        UnitType.Infantry => 'i',
        UnitType.Armor => 't',
        UnitType.Naval => 'n',
        UnitType.Air => 'a',
        UnitType.Missile => 'm',
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Not a unit type."),
    };

    /// <summary>Parses text that must print back to itself.</summary>
    /// <remarks>
    /// <para>Purpose: Turns untrusted text into an ID without throwing.</para>
    /// <para>When to use: When decoding a message or a stored value.</para>
    /// <para>Expected outcome: The ID, or null for leading zeros, ordinal 0, unknown letters, side numbers above 6 and any other text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text to parse.</param>
    public static UnitId? TryParse(string? text)
    {
        GameLog.Trace("Parsing a unit ID of {0} characters", text?.Length);
        if (text is null || text.Length < 5 || text[2] != '-' || (text[0] != 'h' && text[0] != 'a'))
        {
            return null;
        }

        if (!int.TryParse(text.AsSpan(1, 1), NumberStyles.None, CultureInfo.InvariantCulture, out int side) || side is < 1 or > SeatList.MaxSeats)
        {
            return null;
        }

        UnitType? type = Enum.GetValues<UnitType>().Select(value => (UnitType?)value).FirstOrDefault(value => LetterOf(value!.Value) == text[3]);
        if (type is null || !int.TryParse(text.AsSpan(4), NumberStyles.None, CultureInfo.InvariantCulture, out int ordinal) || ordinal < 1)
        {
            return null;
        }

        var id = new UnitId(new SideCode(text[0] == 'h' ? SeatKind.Human : SeatKind.Ai, side), type.Value, ordinal);
        return string.Equals(id.ToString(), text, StringComparison.Ordinal) ? id : null;
    }

    /// <summary>Compares two IDs in the reference's natural order.</summary>
    /// <remarks>
    /// <para>Purpose: Orders by side letter, side number, type letter and then ordinal, so <c>a1-a2</c> comes before <c>a1-a10</c> and every <c>a</c> code before every <c>h</c> code.</para>
    /// <para>When to use: When sorting units for display or output.</para>
    /// <para>Expected outcome: A negative, zero or positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The ID to compare with.</param>
    public int CompareTo(UnitId other)
    {
        int byLetter = Side.Letter.CompareTo(other.Side.Letter);
        if (byLetter != 0)
        {
            return byLetter;
        }

        int bySide = Side.Number.CompareTo(other.Side.Number);
        if (bySide != 0)
        {
            return bySide;
        }

        int byType = LetterOf(Type).CompareTo(LetterOf(other.Type));
        return byType != 0 ? byType : Ordinal.CompareTo(other.Ordinal);
    }

    /// <summary>Whether the left ID sorts before the right one.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison operator that the analyzer asks for.</para>
    /// <para>When to use: In sorting code.</para>
    /// <para>Expected outcome: True when <see cref="CompareTo"/> is negative.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left ID.</param>
    /// <param name="right">The right ID.</param>
    public static bool operator <(UnitId left, UnitId right) => left.CompareTo(right) < 0;

    /// <summary>Whether the left ID sorts after the right one.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison operator that the analyzer asks for.</para>
    /// <para>When to use: In sorting code.</para>
    /// <para>Expected outcome: True when <see cref="CompareTo"/> is positive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left ID.</param>
    /// <param name="right">The right ID.</param>
    public static bool operator >(UnitId left, UnitId right) => left.CompareTo(right) > 0;

    /// <summary>Whether the left ID sorts before or equal to the right one.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison operator that the analyzer asks for.</para>
    /// <para>When to use: In sorting code.</para>
    /// <para>Expected outcome: True when <see cref="CompareTo"/> is not positive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left ID.</param>
    /// <param name="right">The right ID.</param>
    public static bool operator <=(UnitId left, UnitId right) => left.CompareTo(right) <= 0;

    /// <summary>Whether the left ID sorts after or equal to the right one.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison operator that the analyzer asks for.</para>
    /// <para>When to use: In sorting code.</para>
    /// <para>Expected outcome: True when <see cref="CompareTo"/> is not negative.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left ID.</param>
    /// <param name="right">The right ID.</param>
    public static bool operator >=(UnitId left, UnitId right) => left.CompareTo(right) >= 0;

    /// <summary>Prints the ID as <c>h1-i1</c> and so on.</summary>
    /// <returns>The text form that <see cref="TryParse"/> accepts.</returns>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Side}-{LetterOf(Type)}{Ordinal}");
}
