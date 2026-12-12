using System.Globalization;
using AgentWars.Core.Logging;
using H3;
using H3.Extensions;

namespace AgentWars.Core.Geometry;

/// <summary>A valid directed edge between two neighboring H3 cells.</summary>
/// <remarks>
/// <para>Purpose: Holds an edge index that has been checked once, in the way <see cref="HexCell"/> does for cells.</para>
/// <para>When to use: Take one from <see cref="HexGrid.EdgesFrom"/>, or parse text with <see cref="TryParse"/>.</para>
/// <para>Expected outcome: A value that compares by its index and prints as lower-case hexadecimal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public readonly record struct HexEdge
{
    /// <summary>Wraps an index that the caller has already checked.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the geometry code build an edge from a library index that it trusts.</para>
    /// <para>When to use: Only inside <c>AgentWars.Core/Geometry</c>.</para>
    /// <para>Expected outcome: An edge holding the index.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The raw index.</param>
    internal HexEdge(ulong value) => Value = value;

    /// <summary>The raw 64-bit index.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the geometry code the number the library works on.</para>
    /// <para>When to use: Only inside <c>AgentWars.Core/Geometry</c>.</para>
    /// <para>Expected outcome: The index given to the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal ulong Value { get; }

    /// <summary>Parses the hexadecimal text of an edge.</summary>
    /// <remarks>
    /// <para>Purpose: Turns untrusted text into a valid edge without throwing.</para>
    /// <para>When to use: Whenever text names a directed edge.</para>
    /// <para>Expected outcome: The edge, or null for null, empty or malformed text and for an index that is not a valid directed edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text to parse.</param>
    public static HexEdge? TryParse(string? text)
    {
        GameLog.Trace("Parsing an edge of {0} characters", text?.Length);
        return ulong.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ulong value)
            && new H3Index(value).IsValidDirectedEdge() ? new HexEdge(value) : null;
    }

    /// <summary>Prints the edge as lower-case hexadecimal.</summary>
    /// <returns>The text form that <see cref="TryParse"/> accepts.</returns>
    public override string ToString() => Value.ToString("x", CultureInfo.InvariantCulture);
}
