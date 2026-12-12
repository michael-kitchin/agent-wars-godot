using AgentWars.Core.Geometry;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Geometry;

/// <summary>Tests cell parsing, resolution and the pentagon flag against the reference.</summary>
/// <remarks>
/// <para>Purpose: Proves that <see cref="HexCell"/> accepts and refuses the same text as h3-js, and reads the same resolution and pentagon flag.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HexCellTests
{
    /// <summary>Every recorded <c>isValidCell</c> case matches, and bad text gives null.</summary>
    /// <remarks>
    /// <para>Purpose: Proves validity checks, including the empty string, which must give null and not an exception.</para>
    /// <para>When to use: Run it after a change to cell parsing.</para>
    /// <para>Expected outcome: A cell for each valid text and null for each invalid one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ValidityMatchesTheReference() => GoldenCheck.Run("isValidCell", golden =>
        (HexCell.TryParse(golden.Text(0)) is not null) == golden.Result!.Value.GetBoolean() ? null : "validity differs");

    /// <summary>Every recorded <c>getResolution</c> case matches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the resolution property.</para>
    /// <para>When to use: Run it after a change to <see cref="HexCell"/>.</para>
    /// <para>Expected outcome: The same resolution as the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ResolutionMatchesTheReference() => GoldenCheck.Run("getResolution", golden =>
        HexCell.Parse(golden.Text(0)).Resolution == golden.Result!.Value.GetInt32() ? null : "resolution differs");

    /// <summary>Every recorded <c>isPentagon</c> case matches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the pentagon property.</para>
    /// <para>When to use: Run it after a change to <see cref="HexCell"/>.</para>
    /// <para>Expected outcome: The same flag as the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PentagonFlagMatchesTheReference() => GoldenCheck.Run("isPentagon", golden =>
        HexCell.Parse(golden.Text(0)).IsPentagon == golden.Result!.Value.GetBoolean() ? null : "flag differs");

    /// <summary>An upper-case valid cell parses and prints in lower case.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the printed form is the reference's, so cells sort and compare as text.</para>
    /// <para>When to use: Run it after a change to printing.</para>
    /// <para>Expected outcome: The lower-case text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UpperCaseParsesAndPrintsInLowerCase() =>
        Assert.Equal("81003ffffffffff", HexCell.TryParse("81003FFFFFFFFFF")?.ToString());

    /// <summary>Null and spaced text give null, and <c>Parse</c> throws.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that untrusted text never throws from <c>TryParse</c>.</para>
    /// <para>When to use: Run it after a change to parsing.</para>
    /// <para>Expected outcome: Null from <c>TryParse</c> and a FormatException from <c>Parse</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BadTextGivesNullOrThrows()
    {
        Assert.Null(HexCell.TryParse(null));
        Assert.Null(HexCell.TryParse(" 81003ffffffffff"));
        Assert.Throws<FormatException>(() => HexCell.Parse("zz"));
    }

    /// <summary>Sorting cells gives the order of their text.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the order matches the reference's string sort.</para>
    /// <para>When to use: Run it after a change to comparison.</para>
    /// <para>Expected outcome: Sorted cells print in ordinal text order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SortOrderMatchesTextOrder()
    {
        string[] texts = ["8130fffffffffff", "81003ffffffffff", "8408005ffffffff", "81083ffffffffff"];
        HexCell[] cells = [.. texts.Select(HexCell.Parse)];

        Array.Sort(cells);

        Assert.Equal(texts.Order(StringComparer.Ordinal), cells.Select(cell => cell.ToString()));
        Assert.True(cells[0] < cells[1]);
    }
}
