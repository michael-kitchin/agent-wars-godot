using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests the words behind a lobby while its map loads.</summary>
/// <remarks>
/// <para>Purpose: A large map takes seconds to load, and the dark ground must say why.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyPreviewLoadingTests
{
    /// <summary>A loading map is named.</summary>
    [Fact]
    public void ALoadingMapIsNamed() => Assert.Equal("Loading Global\u2026", LobbyPreviewRows.LoadingText("Global"));

    /// <summary>Nothing loading gives no text.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void NothingLoadingGivesNoText(string? name) => Assert.Equal(string.Empty, LobbyPreviewRows.LoadingText(name));
}
