using AgentWars.Presentation.Network;

namespace AgentWars.Presentation.Tests.Network;

/// <summary>Checks the fields, notes and stages of the join screen.</summary>
/// <remarks>
/// <para>Purpose: Checks the fields, notes and stages of the join screen.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class JoinModelTests
{
    /// <summary>Builds an input with the given fields.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test to the field it is about.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: An input with the warning "W".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JoinInput Input(string address, string password = "", JoinPhase phase = JoinPhase.Editing, string? refusal = null, int attempt = 0) =>
        new() { Name = "Halyard", Address = address, Password = password, Phase = phase, Refusal = refusal, Attempt = attempt, Warning = "W" };

    /// <summary>A good address enables Join, and an empty password is fine.</summary>
    /// <remarks>
    /// <para>Purpose: A good address enables Join, and an empty password is fine.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AValidAddressAndNoPasswordCanJoin()
    {
        JoinView view = JoinModel.Of(Input(address: "192.168.1.20:47800"));
        Assert.True(view.CanJoin);
        Assert.Null(view.AddressProblem);
        Assert.Null(view.PasswordProblem);
        Assert.Equal("Join lobby", view.JoinLabel);
        Assert.True(view.FieldsEditable);
        Assert.False(view.CanCancel);
    }

    /// <summary>An empty address disables Join and shows no problem yet.</summary>
    /// <remarks>
    /// <para>Purpose: An empty address disables Join and shows no problem yet.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyAddressDisablesJoinWithoutScoldingTheTypist()
    {
        JoinView view = JoinModel.Of(Input(address: "  "));
        Assert.False(view.CanJoin);
        Assert.Null(view.AddressProblem);
    }

    /// <summary>A bad address shows the problem and disables Join.</summary>
    /// <remarks>
    /// <para>Purpose: A bad address shows the problem and disables Join.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("a b")]
    [InlineData("host:99999")]
    [InlineData("[::1")]
    [InlineData("1.2.3")]
    public void ABadAddressShowsItsProblem(string address)
    {
        JoinView view = JoinModel.Of(Input(address: address));
        Assert.False(view.CanJoin);
        Assert.Equal(JoinModel.AddressProblem, view.AddressProblem);
    }

    /// <summary>A long password is a problem, and the text never holds the password.</summary>
    /// <remarks>
    /// <para>Purpose: A long password is a problem, and the text never holds the password.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APasswordOverSixtyFourCharactersIsRefusedWithoutBeingRepeated()
    {
        string password = new('x', 65);
        JoinView view = JoinModel.Of(Input(address: "host", password: password));
        Assert.False(view.CanJoin);
        Assert.NotNull(view.PasswordProblem);
        Assert.DoesNotContain(password, view.PasswordProblem, StringComparison.Ordinal);
        Assert.True(JoinModel.Of(Input(address: "host", password: new string('x', 64))).CanJoin);
    }

    /// <summary>Each stage locks the fields, words the stage and offers Cancel.</summary>
    /// <remarks>
    /// <para>Purpose: Each stage locks the fields, words the stage and offers Cancel.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(JoinPhase.Connecting, "Connecting…")]
    [InlineData(JoinPhase.SigningIn, "Signing in…")]
    [InlineData(JoinPhase.Reconnecting, "Reconnecting, attempt 3")]
    public void WhileConnectingTheFieldsLockAndCancelShows(JoinPhase phase, string text)
    {
        JoinView view = JoinModel.Of(Input(address: "host", phase: phase, attempt: 3));
        Assert.False(view.FieldsEditable);
        Assert.False(view.CanJoin);
        Assert.True(view.CanCancel);
        Assert.Equal(text, view.Status);
        Assert.False(view.StatusIsError);
    }

    /// <summary>A refusal is an error line and the fields stay as they were.</summary>
    /// <remarks>
    /// <para>Purpose: A refusal is an error line and the fields stay as they were.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARefusalShowsItsSentenceAndKeepsTheFieldsEditable()
    {
        JoinView view = JoinModel.Of(Input(address: "host", refusal: "The password is wrong."));
        Assert.Equal("The password is wrong.", view.Status);
        Assert.True(view.StatusIsError);
        Assert.True(view.FieldsEditable);
        Assert.True(view.CanJoin);
    }

    /// <summary>The notes are there in every state.</summary>
    /// <remarks>
    /// <para>Purpose: The notes are there in every state.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheKeyNoteAndTheWarningAreAlwaysShown()
    {
        JoinView view = JoinModel.Of(Input(address: ""));
        Assert.Contains("no OpenRouter key", view.KeyNote, StringComparison.Ordinal);
        Assert.Equal("W", view.Warning);
        Assert.Contains("16", view.NameHint, StringComparison.Ordinal);
    }
}
