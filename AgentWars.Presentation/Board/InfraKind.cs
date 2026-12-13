namespace AgentWars.Presentation.Board;

/// <summary>What an infrastructure mark shows.</summary>
/// <remarks>
/// <para>Purpose: The reference draws an airplane for an airport, an anchor for a seaport, a yellow disk for a city cell of the close view, and rubble where infrastructure was lost.</para>
/// <para>When to use: In <see cref="InfraMark.Kind"/> and <see cref="GlyphPlace.Kind"/>.</para>
/// <para>Expected outcome: One of four values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum InfraKind
{
    /// <summary>An airplane glyph.</summary>
    Airport,

    /// <summary>An anchor glyph.</summary>
    Seaport,

    /// <summary>A yellow disk on a city cell.</summary>
    City,

    /// <summary>Rubble where a city, airport or seaport was lost.</summary>
    Rubble,
}
