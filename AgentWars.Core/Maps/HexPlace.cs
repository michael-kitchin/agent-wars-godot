using System.Collections.Immutable;

namespace AgentWars.Core.Maps;

/// <summary>The names that a strategic hex goes by.</summary>
/// <remarks>
/// <para>Purpose: A hex tooltip, the selection panel and the sentence about unseen battles name a place. The caption is Electron's own line, and the continents are the names that an unseen battle is reported under.</para>
/// <para>When to use: Read from <see cref="GameMap.Places"/>.</para>
/// <para>Expected outcome: An immutable value. A hex without a name has no entry.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Caption">The caption as runs of text, in order. Concatenated they read as Electron's line.</param>
/// <param name="Continents">The distinct continents of the hex's countries, in the pack's order. A country without a continent gives its own name.</param>
public sealed record HexPlace(ImmutableArray<CaptionPart> Caption, ImmutableArray<string> Continents)
{
    /// <summary>The caption as one string.</summary>
    /// <remarks>
    /// <para>Purpose: Tests and logs compare the words, not the flags.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: The parts' text joined.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CaptionText => string.Concat(Caption.Select(part => part.Text));
}

/// <summary>One run of a caption.</summary>
/// <remarks>
/// <para>Purpose: A heading such as a country is bold and may carry a flag. A country in a list carries a flag. Separators are plain.</para>
/// <para>When to use: Inside <see cref="HexPlace"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The words. A heading includes its colon.</param>
/// <param name="FlagCode">The two-letter code of the flag to draw before the words, or null.</param>
/// <param name="IsHeading">Whether the run is a heading, which Electron draws bold.</param>
public sealed record CaptionPart(string Text, string? FlagCode, bool IsHeading = false);
