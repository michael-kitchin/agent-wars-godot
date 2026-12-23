using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Players;

/// <summary>Checks the words of the questions about removing, releasing and leaving.</summary>
/// <remarks>
/// <para>Purpose: Checks the words of the questions about removing, releasing and leaving.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConfirmTextTests
{
    /// <summary>Removal opens the seat and allows a new join only when a seat is open.</summary>
    /// <remarks>
    /// <para>Purpose: Removal opens the seat and allows a new join only when a seat is open.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RemovingAPlayerPromisesNoMoreThanTheHostDoes()
    {
        ConfirmText connected = RemovePlayerText.Remove("Corsair", true);
        Assert.Equal("Remove Corsair?", connected.Heading);
        Assert.Equal("Remove player", connected.ConfirmLabel);
        Assert.Contains("disconnected", connected.Body, StringComparison.Ordinal);
        Assert.Contains("if a seat is open", connected.Body, StringComparison.Ordinal);
        Assert.DoesNotContain("disconnected", RemovePlayerText.Remove("Corsair", false).Body, StringComparison.Ordinal);
    }

    /// <summary>The question for a row says that a connected player is disconnected and an away one is not, and names an open seat as this player.</summary>
    /// <remarks>
    /// <para>Purpose: The Players tab passes its row to the question, so the away state must not be read as the connected one.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both texts of the removal and the name of the release hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheQuestionForARowReadsItsNameAndPresence()
    {
        PlayersRowView connected = Row("Corsair", "Connected");
        PlayersRowView away = Row("Corsair", "Away");
        PlayersRowView open = Row("Open seat", null);

        Assert.Contains("Corsair is disconnected.", RemovePlayerText.RemoveRow(connected).Body, StringComparison.Ordinal);
        Assert.DoesNotContain("disconnected", RemovePlayerText.RemoveRow(away).Body, StringComparison.Ordinal);
        Assert.Equal("Remove this player?", RemovePlayerText.RemoveRow(open).Heading);
        Assert.Equal("Remove this player?", RemovePlayerText.RemoveRow(null).Heading);
        Assert.Equal("Release Corsair's seat?", RemovePlayerText.ReleaseRow(away).Heading);
        Assert.Equal("Release this player's seat?", RemovePlayerText.ReleaseRow(null).Heading);
    }

    /// <summary>Makes a row with a name and the right-hand cell.</summary>
    private static PlayersRowView Row(string name, string? right) => new() { Seat = 2, Name = name, Detail = string.Empty, Right = right, Badges = [], Actions = new RowActions(false, false, false, false), Highlight = false };

    /// <summary>Release words the open seat and the standing orders.</summary>
    /// <remarks>
    /// <para>Purpose: Release words the open seat and the standing orders.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReleasingASeatSaysWhoCanTakeItAndWhatItDoesMeanwhile()
    {
        ConfirmText release = RemovePlayerText.Release("Halyard");
        Assert.Equal("Release Halyard's seat?", release.Heading);
        Assert.Equal("Release seat", release.ConfirmLabel);
        Assert.Contains("standing orders", release.Body, StringComparison.Ordinal);
    }

    /// <summary>Solo play asks nothing, a guest keeps the seat, and a host ends the match for all.</summary>
    /// <remarks>
    /// <para>Purpose: Solo play asks no question before Leave match or Quit, and the two kinds of network play do.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SoloAsksNothingAndTheOthersDiffer()
    {
        Assert.False(LeaveMatchText.Asks(LeaveKind.Solo));
        Assert.True(LeaveMatchText.Asks(LeaveKind.Guest));
        Assert.True(LeaveMatchText.Asks(LeaveKind.HostWithGuests));
        Assert.Contains("seat is kept", LeaveMatchText.Leave(LeaveKind.Guest).Body, StringComparison.Ordinal);
        Assert.Contains("ends for everyone", LeaveMatchText.Leave(LeaveKind.HostWithGuests).Body, StringComparison.Ordinal);
        Assert.Equal("Quit", LeaveMatchText.Quit(LeaveKind.Guest).ConfirmLabel);
    }
}
