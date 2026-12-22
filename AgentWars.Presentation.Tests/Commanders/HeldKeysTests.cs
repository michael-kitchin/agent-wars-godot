using AgentWars.Presentation.Commanders;

namespace AgentWars.Presentation.Tests.Commanders;

/// <summary>Tests the keys that the host's lobby holds apart from the shared store.</summary>
/// <remarks>
/// <para>Purpose: A key that the popover accepted must come back when a redraw cleared it before the row's flag was set, and must not come back in any other state.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HeldKeysTests
{
    /// <summary>A key whose flag is set and whose store is empty comes back.</summary>
    [Fact]
    public void ALostKeyComesBackOnceTheFlagIsSet()
    {
        var held = new HeldKeys<string>();
        held.Note(2, "key-a");

        Assert.Equal("key-a", held.Lost(2, flagged: true, stored: false));
    }

    /// <summary>Nothing comes back while the flag is not set, while the store has the key, or for another row.</summary>
    [Theory]
    [InlineData(2, false, false)]
    [InlineData(2, true, true)]
    [InlineData(3, true, false)]
    public void NothingComesBackInTheOtherStates(int row, bool flagged, bool stored)
    {
        var held = new HeldKeys<string>();
        held.Note(2, "key-a");

        Assert.Null(held.Lost(row, flagged, stored));
    }

    /// <summary>A key that was taken away, or a lobby that was cleared, comes back no more.</summary>
    [Fact]
    public void ARemovedKeyAndAClearedLobbyHoldNothing()
    {
        var held = new HeldKeys<string>();
        held.Note(2, "key-a");
        held.Note(2, null);
        held.Note(4, "key-b");
        held.Clear();

        Assert.Null(held.Lost(2, true, false));
        Assert.Null(held.Lost(4, true, false));
    }

    /// <summary>A newer key replaces the older one of its row.</summary>
    [Fact]
    public void ANewerKeyReplacesTheOlder()
    {
        var held = new HeldKeys<string>();
        held.Note(1, "old");
        held.Note(1, "new");

        Assert.Equal("new", held.Lost(1, true, false));
    }
}
