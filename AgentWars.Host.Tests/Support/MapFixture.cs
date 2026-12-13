using AgentWars.Core.Maps;

namespace AgentWars.Host.Tests.Support;

/// <summary>Loads one small regional map once for all the tests of a class.</summary>
/// <remarks>
/// <para>Purpose: Loading a map reads and checks several packs, so a class shares one loaded map through xUnit instead of a static field.</para>
/// <para>When to use: Declare <c>IClassFixture&lt;MapFixture&gt;</c> on a test class and take the fixture in its constructor.</para>
/// <para>Expected outcome: The Western Europe map, a land map with room to march, which takes up to four sides.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapFixture
{
    /// <summary>Loads the map.</summary>
    /// <remarks>
    /// <para>Purpose: Runs once for each test class.</para>
    /// <para>When to use: Called by xUnit.</para>
    /// <para>Expected outcome: <see cref="Map"/> is set.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">A pack is missing or fails its checks.</exception>
    public MapFixture() => Map = GameMapLoader.Load(PackFolder.Root(), "western_europe");

    /// <summary>The loaded map.</summary>
    /// <remarks>
    /// <para>Purpose: The map every session in the class plays on.</para>
    /// <para>When to use: Passed to a harness or a client.</para>
    /// <para>Expected outcome: An immutable map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public GameMap Map { get; }
}
