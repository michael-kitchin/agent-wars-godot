using AgentWars.Presentation.Network;

namespace AgentWars.Presentation.Tests.Network;

/// <summary>Checks the Open to players dialog.</summary>
/// <remarks>
/// <para>Purpose: Checks the Open to players dialog.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OpenToPlayersModelTests
{
    /// <summary>Builds an input.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test to the field it is about.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: An input with the warning "W".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static OpenToPlayersInput Input(string port, string password, OpenToPlayersPhase phase, IReadOnlyList<string>? addresses = null) =>
        new() { Port = port, Password = password, Phase = phase, Addresses = addresses ?? [], ThisComputerOnly = false, Warning = "W", FailureText = null };

    /// <summary>A closed door offers Open to players and lists no address.</summary>
    /// <remarks>
    /// <para>Purpose: A closed door offers Open to players and lists no address.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AClosedDoorWithAGoodPortCanBeOpenedAndShowsNoAddress()
    {
        OpenToPlayersView view = OpenToPlayersModel.Of(Input("47800", "pw", OpenToPlayersPhase.Closed));
        Assert.Equal("Open to players", view.ButtonLabel);
        Assert.True(view.CanPress);
        Assert.True(view.FieldsEditable);
        Assert.Empty(view.Addresses);
        Assert.Null(view.ClosingNote);
        Assert.Equal("Closed. Nobody can join or come back.", view.Status);
    }

    /// <summary>An open door lists each address with the port and offers the close button.</summary>
    /// <remarks>
    /// <para>Purpose: An open door lists each address with the port and offers the close button.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOpenDoorListsTheAddressesWithThePortAndOffersToClose()
    {
        OpenToPlayersView view = OpenToPlayersModel.Of(Input("5000", "pw", OpenToPlayersPhase.Open, ["192.168.1.20", "fe80::1"]));
        Assert.Equal(["192.168.1.20:5000", "[fe80::1]:5000"], view.Addresses.Select(line => line.Text));
        Assert.Equal("Stop letting players in", view.ButtonLabel);
        Assert.False(view.FieldsEditable);
        Assert.Contains("Nobody can join or come back", view.ClosingNote, StringComparison.Ordinal);
    }

    /// <summary>A port outside 1 to 65535 is a problem.</summary>
    /// <remarks>
    /// <para>Purpose: A port outside 1 to 65535 is a problem.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("0")]
    [InlineData("65536")]
    [InlineData("abc")]
    [InlineData("-1")]
    public void ABadPortShowsAProblemAndDisablesTheButton(string port)
    {
        OpenToPlayersView view = OpenToPlayersModel.Of(Input(port, "pw", OpenToPlayersPhase.Closed));
        Assert.NotNull(view.PortProblem);
        Assert.False(view.CanPress);
    }

    /// <summary>The warning is strong only while the password is empty.</summary>
    /// <remarks>
    /// <para>Purpose: The warning is strong only while the password is empty.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyPasswordMakesTheWarningStandOutAndAPasswordDoesNot()
    {
        Assert.True(OpenToPlayersModel.Of(Input("47800", string.Empty, OpenToPlayersPhase.Closed)).WarningStrong);
        Assert.False(OpenToPlayersModel.Of(Input("47800", "x", OpenToPlayersPhase.Closed)).WarningStrong);
        Assert.Equal("W", OpenToPlayersModel.Of(Input("47800", "x", OpenToPlayersPhase.Closed)).Warning);
    }

    /// <summary>A busy port is told in words and leaves the dialog editable.</summary>
    /// <remarks>
    /// <para>Purpose: A busy port is told in words and leaves the dialog editable.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABusyPortIsASentenceNamingThePort()
    {
        OpenToPlayersView view = OpenToPlayersModel.Of(Input("47800", "pw", OpenToPlayersPhase.PortBusy));
        Assert.Equal("Port 47800 is already in use on this computer. Choose another port.", view.Status);
        Assert.True(view.StatusIsError);
        Assert.True(view.CanPress);
    }

    /// <summary>A failed opening with no sentence of its own points to the log, and a failed closing is worded.</summary>
    [Fact]
    public void AFailureThatHasNoSentenceOfItsOwnPointsToTheLog()
    {
        OpenToPlayersView opening = OpenToPlayersModel.Of(Input("47800", "pw", OpenToPlayersPhase.Failed));
        OpenToPlayersView closing = OpenToPlayersModel.Of(Input("47800", "pw", OpenToPlayersPhase.Failed) with { FailureText = OpenToPlayersModel.CloseFailed });

        Assert.Equal("The door could not be opened. The log has the details.", opening.Status);
        Assert.Equal("The door could not be closed. The log has the details.", closing.Status);
        Assert.True(opening.StatusIsError);
    }

    /// <summary>A long password disables the button and is not repeated.</summary>
    /// <remarks>
    /// <para>Purpose: A long password disables the button and is not repeated.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APasswordOverSixtyFourCharactersCannotBeUsed()
    {
        string password = new('x', 65);
        OpenToPlayersView view = OpenToPlayersModel.Of(Input("47800", password, OpenToPlayersPhase.Closed));
        Assert.False(view.CanPress);
        Assert.DoesNotContain(password, view.PasswordProblem, StringComparison.Ordinal);
    }

    /// <summary>While the door opens, the fields lock and the button waits.</summary>
    /// <remarks>
    /// <para>Purpose: While the door opens, the fields lock and the button waits.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpeningLocksTheDialogUntilTheDoorAnswers()
    {
        OpenToPlayersView view = OpenToPlayersModel.Of(Input("47800", "pw", OpenToPlayersPhase.Opening));
        Assert.False(view.FieldsEditable);
        Assert.False(view.CanPress);
        Assert.Equal("Opening…", view.Status);
    }

    /// <summary>The launch option is stated, and another failure shows its own sentence.</summary>
    /// <remarks>
    /// <para>Purpose: The launch option is stated, and another failure shows its own sentence.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThisComputerOnlyIsSaidPlainlyAndAnotherFailureShowsItsSentence()
    {
        OpenToPlayersView local = OpenToPlayersModel.Of(Input("47800", "pw", OpenToPlayersPhase.Open) with { ThisComputerOnly = true });
        Assert.Contains("this computer only", local.FirewallNote, StringComparison.Ordinal);
        Assert.Equal("Open on this computer only.", local.Status);
        OpenToPlayersView failed = OpenToPlayersModel.Of(Input("47800", "pw", OpenToPlayersPhase.Failed) with { FailureText = "Nope." });
        Assert.Equal("Nope.", failed.Status);
    }
}
