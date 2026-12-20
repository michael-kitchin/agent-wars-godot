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

    /// <summary>Solo reads as it does today, a guest keeps the seat, and a host ends the match for all.</summary>
    /// <remarks>
    /// <para>Purpose: Solo reads as it does today, a guest keeps the seat, and a host ends the match for all.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SoloKeepsTodaysWordsAndTheOthersDiffer()
    {
        Assert.Equal(new ConfirmText("Leave this match?", "The match ends and cannot be opened again in this version.", "Leave match"), LeaveMatchText.Leave(LeaveKind.Solo));
        Assert.Equal(new ConfirmText("Quit Agent Wars?", "The match ends and cannot be opened again in this version.", "Quit"), LeaveMatchText.Quit(LeaveKind.Solo));
        Assert.Contains("seat is kept", LeaveMatchText.Leave(LeaveKind.Guest).Body, StringComparison.Ordinal);
        Assert.Contains("ends for everyone", LeaveMatchText.Leave(LeaveKind.HostWithGuests).Body, StringComparison.Ordinal);
        Assert.Equal("Quit", LeaveMatchText.Quit(LeaveKind.Guest).ConfirmLabel);
    }
}
