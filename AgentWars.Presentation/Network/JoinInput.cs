namespace AgentWars.Presentation.Network;

/// <summary>What the join screen holds.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="JoinModel"/>: the three fields, the connection's stage, a refusal that is on show, and the warning text.</para>
/// <para>When to use: Built by the screen each time a field or the stage changes, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record JoinInput
{
    /// <summary>The player's name as typed in the name field.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the whole form in one input, so the screen hands <see cref="JoinModel.Of"/> everything it holds.</para>
    /// <para>When to use: The join screen (<c>JoinScreen</c>) sets it from its name field, and <c>JoinedLobby</c> sets it when it words a reconnect notice. <see cref="JoinModel.Of"/> does not read it: the name hint does not depend on it.</para>
    /// <para>Expected outcome: The raw text of the field, possibly empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Name { get; init; }

    /// <summary>The host's address as typed in the address field.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the address problem shows and whether Join can be pressed.</para>
    /// <para>When to use: The join screen sets it from its address field. <see cref="JoinModel.Of"/> parses it with the default port.</para>
    /// <para>Expected outcome: The raw text of the field. Empty or blank text shows no problem but keeps Join disabled; text that does not parse as a host name or IP address with an optional port shows <see cref="JoinModel.AddressProblem"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Address { get; init; }

    /// <summary>The password as typed in the password field.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the password problem shows and whether Join can be pressed. Only its length is read here, and the text is never copied into a shown sentence.</para>
    /// <para>When to use: The join screen sets it from its password field. <see cref="JoinModel.Of"/> compares its length with <see cref="JoinModel.MaxPassword"/>.</para>
    /// <para>Expected outcome: The raw text of the field. Empty is allowed; more than <see cref="JoinModel.MaxPassword"/> characters shows the password problem and disables Join.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Password { get; init; }

    /// <summary>The stage the connection to the host has reached.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the fields can be edited, whether Join or Cancel is offered, and which status line shows.</para>
    /// <para>When to use: The join screen sets it as the connection moves on, and <c>JoinedLobby</c> sets <see cref="JoinPhase.Reconnecting"/>. <see cref="JoinModel.Of"/> reads it.</para>
    /// <para>Expected outcome: <see cref="JoinPhase.Editing"/> leaves the fields editable and shows only a refusal, if any; every other stage locks the fields, offers Cancel and shows a progress line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required JoinPhase Phase { get; init; }

    /// <summary>The sentence of the last refusal or failure, or null when there is none.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the join screen show why the last attempt ended, with the connection's own wording.</para>
    /// <para>When to use: The join screen sets it when an attempt is refused or fails. <see cref="JoinModel.Of"/> shows it as the status only in <see cref="JoinPhase.Editing"/>.</para>
    /// <para>Expected outcome: A non-blank sentence shows as an error status line; null or blank text shows no status line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Refusal { get; init; }

    /// <summary>The number of the current reconnect attempt.</summary>
    /// <remarks>
    /// <para>Purpose: Words the status line while <see cref="JoinPhase.Reconnecting"/>.</para>
    /// <para>When to use: The join screen and <c>JoinedLobby</c> set it from the link's attempt count. <see cref="JoinModel.Of"/> reads it only while reconnecting.</para>
    /// <para>Expected outcome: A count from 1; a value below 1 is shown as attempt 1. Other stages ignore it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Attempt { get; init; }

    /// <summary>The connection warning text, passed in as a string because this project cannot reference the host's.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the join screen show the host's warning about connections without this project depending on the host.</para>
    /// <para>When to use: <c>JoinFlow</c> gives the join screen the host's <c>ConnectionWarning.Text</c>, and the screen passes it here; <c>JoinedLobby</c> passes an empty string. <see cref="JoinModel.Of"/> copies it to <see cref="JoinView.Warning"/>.</para>
    /// <para>Expected outcome: The sentence to show unchanged; empty shows no warning text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Warning { get; init; }
}
