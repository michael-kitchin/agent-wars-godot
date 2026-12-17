using System.Text.Json.Nodes;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests that a stored battle is read as strictly as the rules compare it.</summary>
/// <remarks>
/// <para>Purpose: A match file that names a parent other than the sub-unit's own, or a weather in another case, is damaged and must be refused, not read as something else.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleJsonReadTests
{
    /// <summary>Refuses a sub-unit whose stored parent is not its id's parent.</summary>
    /// <remarks>
    /// <para>Purpose: The parent is part of the id, so a different stored parent means the file was changed or damaged.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A storage exception for the changed parent, and a clean read of the unchanged file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADifferentStoredParentIsRefused()
    {
        var world = BattleWorld.Start();
        string json = BattleJson.Write(world.With(BattleWorld.Sub(world.Human, UnitType.Infantry, 1, world.Center)).Battle);
        Assert.Single(BattleJson.Read(json).SubUnits);

        JsonNode node = JsonNode.Parse(json)!;
        node["subUnits"]![0]!["parentUnitId"] = "someone-else";

        Assert.Throws<MatchStorageException>(() => BattleJson.Read(node.ToJsonString()));
    }

    /// <summary>Refuses a weather that is not in the stored spelling.</summary>
    /// <remarks>
    /// <para>Purpose: The rules compare weather exactly, so a read must not accept another case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A storage exception for "Rain", and a clean read of "rain".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WeatherIsReadInItsStoredSpelling()
    {
        var world = BattleWorld.Start();
        JsonNode node = JsonNode.Parse(BattleJson.Write(world.With(BattleWorld.Sub(world.Human, UnitType.Infantry, 1, world.Center)).Battle))!;
        node["weather"] = "rain";
        Assert.Equal(WeatherState.Rain, BattleJson.Read(node.ToJsonString()).Weather);

        node["weather"] = "Rain";

        Assert.Throws<MatchStorageException>(() => BattleJson.Read(node.ToJsonString()));
    }
}
