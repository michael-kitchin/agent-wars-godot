using AgentWars.Core.Maps;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Checks the size bound of a batch of edits against the maps.</summary>
/// <remarks>
/// <para>Purpose: A player who selects every build hex of the global map must fit in one batch.</para>
/// <para>When to use: After a change to the bound or to the global map.</para>
/// <para>Expected outcome: The bound is at least the global map's hex count.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class EditBatchLimitTests
{
    /// <summary>The bound covers every hex of the global map.</summary>
    [Fact]
    public void ABatchHoldsEveryHexOfTheGlobalMap()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "global");

        Assert.True(EditBatchRequest.MaxEdits >= map.Hexes.Count, $"{map.Hexes.Count} hexes");
    }
}
