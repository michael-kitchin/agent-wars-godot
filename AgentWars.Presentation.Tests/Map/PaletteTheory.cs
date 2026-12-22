using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Gives a theory every map palette to run over.</summary>
/// <remarks>
/// <para>Purpose: The relational rules of readability must hold for the current palette and for every candidate, so each such test runs once for each palette by name.</para>
/// <para>When to use: As <c>[MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]</c> on a theory whose first argument is the palette's name, and read the palette with <see cref="Of"/>.</para>
/// <para>Expected outcome: One test case for each palette in <see cref="MapPalettes.All"/>. No test chooses a palette for the program.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PaletteTheory
{
    /// <summary>The names of every palette, as theory data.</summary>
    /// <remarks>
    /// <para>Purpose: Names are plain strings, so each case is its own test.</para>
    /// <para>When to use: As the member data of a theory.</para>
    /// <para>Expected outcome: One row for each palette.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> Names => [.. MapPalettes.All.Select(palette => palette.Name)];

    /// <summary>Finds a palette by its name.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a theory's name back into the palette.</para>
    /// <para>When to use: At the top of a theory.</para>
    /// <para>Expected outcome: The palette.</para>
    /// <para>Exceptions: An invalid operation exception for an unknown name.</para>
    /// </remarks>
    /// <param name="name">The palette's name.</param>
    public static MapPalette Of(string name) => MapPalettes.TryFind(name, out MapPalette palette) ? palette : throw new InvalidOperationException("No such palette.");
}
