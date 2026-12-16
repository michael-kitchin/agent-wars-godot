using AgentWars.Core.Maps;
using AgentWars.Core.Units;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the unit types of the sample coins.</summary>
/// <remarks>
/// <para>Purpose: The proof's and the battle's coins show the match's symbols, in turn: infantry, armor, air and missile.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class SampleCoinTypeTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public SampleCoinTypeTests(MapFixture maps) => _maps = maps;

    /// <summary>The map proof's coins take the four types in turn and give the same types again.</summary>
    /// <remarks>
    /// <para>Purpose: The types are part of the proof's fixed content.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Coin number n has the type n modulo four, and a second board gives the same coins.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheProofsCoinsTakeTheFourTypesInTurn()
    {
        GameMap map = _maps.Map("western_europe");
        SampleBoard board = SampleBoard.Create(map);
        for (int index = 0; index < board.Coins.Length; index++)
        {
            Assert.Equal(new[] { UnitType.Infantry, UnitType.Armor, UnitType.Air, UnitType.Missile }[index % 4], board.Coins[index].Type);
        }

        Assert.Equal(SampleBoard.Create(map).Coins, board.Coins);
        Assert.True(board.Coins.Length >= 4, "The proof needs a coin of each type.");
    }
}
