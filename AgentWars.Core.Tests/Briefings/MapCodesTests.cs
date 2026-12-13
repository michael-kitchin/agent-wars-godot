using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings;

/// <summary>Tests the two directions of the hex codes.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>hexCoordinates.test.ts</c> and <c>hexCodeTranslator.test.ts</c>: codes are unique, every hex round-trips, the table is stable and follows the map, and wrong codes are refused with the reference's sentences.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapCodesTests
{
    /// <summary>Every hex of two maps has its own code and finds itself again.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's "unique across all cells" and "full round trip for every cell".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Distinct two-character codes that lead back to their hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map.</param>
    [Theory]
    [InlineData("global")]
    [InlineData("western_europe")]
    public void EveryHexRoundTrips(string mapId)
    {
        GameMap map = RecordedStates.MapOf(mapId);
        MapCodes codes = MapCodes.For(map);

        string[] all = [.. map.Hexes.Keys.Select(codes.Code)];

        Assert.Equal(map.Hexes.Count, all.Distinct(StringComparer.Ordinal).Count());
        Assert.All(all, code => Assert.Equal(2, code.Length));
        Assert.All(map.Hexes.Keys, cell => Assert.Equal(cell, codes.Cell(codes.Code(cell))));
    }

    /// <summary>The table is built once for a map, and two maps have different tables.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's "stable across an explicit re-init" and "follows the active map".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same object for the same map, and the first code of a hex of one map unlike the other's when they differ.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTableIsBuiltOncePerMap()
    {
        GameMap europe = RecordedStates.MapOf("western_europe");
        GameMap world = RecordedStates.MapOf("global");

        Assert.Same(MapCodes.For(europe), MapCodes.For(europe));
        Assert.NotSame(MapCodes.For(europe), MapCodes.For(world));
        Assert.Equal("AA", MapCodes.For(europe).Code(HexCell.Parse("831f25fffffffff")));
    }

    /// <summary>A wrong code is refused with the reference's words, or answered with null.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>isValidHexCode</c> and the two ways <c>codeToH3</c> fails. Lower case, a third character and a trailing newline are not codes.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False and null from the soft lookups, and the listed sentences from the strict ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WrongCodesAreRefused()
    {
        MapCodes codes = MapCodes.For(RecordedStates.MapOf("western_europe"));

        Assert.True(codes.IsValid("AA"));
        Assert.All(new[] { "aa", "!!", "AAA", "A", "AA\n", "ZZ", string.Empty }, code => Assert.False(codes.IsValid(code)));
        Assert.Null(codes.TryCell(null));
        Assert.Equal("hex-code-translator: invalid hex code format \"aa\"", Assert.Throws<InvalidOperationException>(() => codes.Cell("aa")).Message);
        Assert.Equal("hex-code-translator: unknown hex code \"ZZ\" for mode=strategic", Assert.Throws<InvalidOperationException>(() => codes.Cell("ZZ")).Message);
        Assert.Equal("hex-code-translator: no code for H3 in active context (mode=strategic)", Assert.Throws<InvalidOperationException>(() => codes.Code(HexCell.Parse("81033ffffffffff"))).Message);
    }
}
