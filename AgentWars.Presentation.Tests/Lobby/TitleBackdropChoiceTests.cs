using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests which map the title screen shows behind it.</summary>
/// <remarks>
/// <para>Purpose: Proves the backdrop follows the map the new-game screen opens on.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TitleBackdropChoiceTests
{
    private static readonly ImmutableArray<MapSummary> Maps = [new("global", "Global", 6, []), new("western_europe", "Western Europe", 4, [])];

    /// <summary>With no remembered map the first installed one is chosen, and with none installed there is none.</summary>
    [Fact]
    public void TheFirstInstalledMapIsTheDefault()
    {
        Assert.Equal("global", TitleBackdropChoice.MapFor(null, Maps));
        Assert.Null(TitleBackdropChoice.MapFor(null, []));
    }

    /// <summary>A remembered map is used when it is installed, and ignored when it is not.</summary>
    [Fact]
    public void ARememberedMapIsUsedOnlyWhenInstalled()
    {
        Assert.Equal("western_europe", TitleBackdropChoice.MapFor("western_europe", Maps));
        Assert.Equal("global", TitleBackdropChoice.MapFor("oceania", Maps));
    }
}
