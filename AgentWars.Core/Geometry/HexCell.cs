using System.Globalization;
using AgentWars.Core.Logging;
using H3;

namespace AgentWars.Core.Geometry;

/// <summary>A valid H3 cell.</summary>
/// <remarks>
/// <para>Purpose: Holds a cell index that has been checked once, so geometry never has to ask whether it is valid. It is the only cell type outside <c>AgentWars.Core/Geometry</c>, which keeps the H3 library out of every other project.</para>
/// <para>When to use: Make one with <see cref="TryParse"/> or <see cref="Parse"/>, or take one from <see cref="HexGrid"/>. <c>default(HexCell)</c> is not a valid cell, so never use it as a stand-in for none. Use a nullable cell.</para>
/// <para>Expected outcome: A value that compares by its index, orders by it, and prints as the 15 lower-case hexadecimal digits that the reference uses.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public readonly record struct HexCell : IComparable<HexCell>
{
    /// <summary>Wraps an index that the caller has already checked.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the geometry code build a cell from a library index that it trusts.</para>
    /// <para>When to use: Only inside <c>AgentWars.Core/Geometry</c>, after the index came from the library or from <see cref="TryParse"/>.</para>
    /// <para>Expected outcome: A cell holding the index.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The raw index.</param>
    internal HexCell(ulong value) => Value = value;

    /// <summary>The raw 64-bit index.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the geometry code the number the library works on.</para>
    /// <para>When to use: Only inside <c>AgentWars.Core/Geometry</c>.</para>
    /// <para>Expected outcome: The index given to the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal ulong Value { get; }

    /// <summary>The cell as a library index.</summary>
    /// <remarks>
    /// <para>Purpose: Hides the conversion so that the library type does not leak into signatures.</para>
    /// <para>When to use: Only inside <c>AgentWars.Core/Geometry</c>.</para>
    /// <para>Expected outcome: An index with the same bits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal H3Index Index => new(Value);

    /// <summary>The H3 resolution of the cell, from 0 to 15.</summary>
    /// <remarks>
    /// <para>Purpose: Tells strategic from tactical cells.</para>
    /// <para>When to use: When checking that two cells can be compared, or when choosing a parent or child resolution.</para>
    /// <para>Expected outcome: The resolution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Resolution => Index.Resolution;

    /// <summary>Whether the cell is one of the twelve pentagons at its resolution.</summary>
    /// <remarks>
    /// <para>Purpose: Pentagons have five neighbors and break some distance and path answers.</para>
    /// <para>When to use: When a rule or a test needs to treat pentagons specially.</para>
    /// <para>Expected outcome: True for a pentagon.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsPentagon => Index.IsPentagon;

    /// <summary>Parses the hexadecimal text of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Turns untrusted text, such as a map file or a model reply, into a valid cell without throwing.</para>
    /// <para>When to use: Whenever text names a cell. Upper-case digits are accepted, and the result prints in lower case.</para>
    /// <para>Expected outcome: The cell, or null for null, empty or malformed text, and for an index that is not a valid cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text to parse.</param>
    public static HexCell? TryParse(string? text)
    {
        GameLog.Trace("Parsing a cell of {0} characters", text?.Length);
        return ParseQuietly(text);
    }

    /// <summary>Parses the hexadecimal text of a cell without logging.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the map loader parse hundreds of thousands of cells without one log line each. Same answer as <see cref="TryParse"/>.</para>
    /// <para>When to use: Only from loops in code that reads map files.</para>
    /// <para>Expected outcome: The cell, or null for null, empty or malformed text, and for an index that is not a valid cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text to parse.</param>
    internal static HexCell? ParseQuietly(string? text) =>
        ulong.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ulong value)
            && new H3Index(value).IsValidCell ? new HexCell(value) : null;

    /// <summary>Parses the hexadecimal text of a cell and throws for bad text.</summary>
    /// <remarks>
    /// <para>Purpose: Gives code that holds trusted text, such as a test, a shorter way to get a cell.</para>
    /// <para>When to use: Only when the text must be valid. Use <see cref="TryParse"/> for anything from outside.</para>
    /// <para>Expected outcome: The cell.</para>
    /// </remarks>
    /// <param name="text">The text to parse.</param>
    /// <exception cref="FormatException">The text is not the index of a valid cell.</exception>
    public static HexCell Parse(string text) =>
        TryParse(text) ?? throw new FormatException("Not a valid H3 cell.");

    /// <summary>Prints the cell as lower-case hexadecimal.</summary>
    /// <returns>The text form that <see cref="TryParse"/> accepts.</returns>
    public override string ToString() => Value.ToString("x", CultureInfo.InvariantCulture);

    /// <summary>Orders cells by their index.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the same order as the reference's string sort, because every cell prints as 15 lower-case digits. It is implemented explicitly, because a public method would have to log, and one sort would then write thousands of lines.</para>
    /// <para>When to use: Through <see cref="IComparable{T}"/>, such as in a sort, or with the comparison operators.</para>
    /// <para>Expected outcome: A negative, zero or positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The cell to compare with.</param>
    int IComparable<HexCell>.CompareTo(HexCell other) => Value.CompareTo(other.Value);

    /// <summary>True when the left cell sorts before the right one.</summary>
    /// <remarks>
    /// <para>Purpose: Completes the comparison operators that go with <see cref="IComparable{T}"/>.</para>
    /// <para>When to use: When ordering cells in code.</para>
    /// <para>Expected outcome: True when the left index is smaller.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left cell.</param>
    /// <param name="right">The right cell.</param>
    public static bool operator <(HexCell left, HexCell right) => left.Value < right.Value;

    /// <summary>True when the left cell sorts after the right one.</summary>
    /// <remarks>
    /// <para>Purpose: Completes the comparison operators that go with <see cref="IComparable{T}"/>.</para>
    /// <para>When to use: When ordering cells in code.</para>
    /// <para>Expected outcome: True when the left index is larger.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left cell.</param>
    /// <param name="right">The right cell.</param>
    public static bool operator >(HexCell left, HexCell right) => left.Value > right.Value;

    /// <summary>True when the left cell sorts before the right one or equals it.</summary>
    /// <remarks>
    /// <para>Purpose: Completes the comparison operators that go with <see cref="IComparable{T}"/>.</para>
    /// <para>When to use: When ordering cells in code.</para>
    /// <para>Expected outcome: True when the left index is not larger.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left cell.</param>
    /// <param name="right">The right cell.</param>
    public static bool operator <=(HexCell left, HexCell right) => left.Value <= right.Value;

    /// <summary>True when the left cell sorts after the right one or equals it.</summary>
    /// <remarks>
    /// <para>Purpose: Completes the comparison operators that go with <see cref="IComparable{T}"/>.</para>
    /// <para>When to use: When ordering cells in code.</para>
    /// <para>Expected outcome: True when the left index is not smaller.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left cell.</param>
    /// <param name="right">The right cell.</param>
    public static bool operator >=(HexCell left, HexCell right) => left.Value >= right.Value;
}
