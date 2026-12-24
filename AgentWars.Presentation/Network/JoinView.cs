namespace AgentWars.Presentation.Network;

/// <summary>Everything the join screen shows, worked out.</summary>
/// <remarks>
/// <para>Purpose: The labels, problems, notes and button states of the join panel, so the screen only draws them.</para>
/// <para>When to use: Built by <see cref="JoinModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record. A problem is null when the field is fine or still empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record JoinView
{
    /// <summary>The join panel's title.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the panel's title with the rest of its wording.</para>
    /// <para>When to use: <see cref="JoinModel.Of"/> sets it to <see cref="JoinModel.Title"/>. Nothing reads this copy yet: the join screen draws its top bar from <see cref="JoinModel.Title"/> directly.</para>
    /// <para>Expected outcome: Always "Join multiplayer".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Title { get; init; }

    /// <summary>The note under the name field.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player who sees the name and how long it may be.</para>
    /// <para>When to use: <see cref="JoinModel.Of"/> sets it; the join screen shows it under the name field.</para>
    /// <para>Expected outcome: A sentence that names the nickname length limit; never empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string NameHint { get; init; }

    /// <summary>The problem with the typed address, or null when there is none to show.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player why Join is disabled when the address cannot be parsed.</para>
    /// <para>When to use: <see cref="JoinModel.Of"/> sets it; the join screen shows it under the address field, or hides that line when it is null.</para>
    /// <para>Expected outcome: <see cref="JoinModel.AddressProblem"/> when the address is not blank and does not parse; null when it parses or is still blank.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? AddressProblem { get; init; }

    /// <summary>The problem with the typed password, or null when there is none.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player why Join is disabled when the password is too long.</para>
    /// <para>When to use: <see cref="JoinModel.Of"/> sets it; the join screen shows it under the password field, or hides that line when it is null.</para>
    /// <para>Expected outcome: A sentence naming <see cref="JoinModel.MaxPassword"/> when the password is longer than that; null otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? PasswordProblem { get; init; }

    /// <summary>The note that the host runs the game and that joining needs no OpenRouter key.</summary>
    /// <remarks>
    /// <para>Purpose: Reassures a joining player that no key of theirs is used.</para>
    /// <para>When to use: <see cref="JoinModel.Of"/> sets it to <see cref="JoinModel.KeyNote"/>; the join screen shows it as the panel's note.</para>
    /// <para>Expected outcome: Always the text of <see cref="JoinModel.KeyNote"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string KeyNote { get; init; }

    /// <summary>The connection warning shown on the join panel.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the host's warning about connections that the screen was given.</para>
    /// <para>When to use: <see cref="JoinModel.Of"/> sets it from <see cref="JoinInput.Warning"/>; the join screen shows it in its warning label.</para>
    /// <para>Expected outcome: The input's warning, unchanged; empty shows no warning text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Warning { get; init; }

    /// <summary>The line about the connection's progress or the last refusal, or null when there is nothing to report.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player what the connection is doing or why the last attempt ended.</para>
    /// <para>When to use: <see cref="JoinModel.Of"/> sets it from <see cref="JoinInput.Phase"/> and <see cref="JoinInput.Refusal"/>; the join screen shows it and hides the status line when it is null. <c>JoinedLobby</c> shows it as a reconnect notice.</para>
    /// <para>Expected outcome: "Connecting…", "Signing in…" or "Reconnecting, attempt N" while a connection is under way; the refusal while editing; null while editing with no refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Status { get; init; }

    /// <summary>Whether the status line reports a refusal or failure.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the color of the status line.</para>
    /// <para>When to use: <see cref="JoinModel.Of"/> sets it; the join screen colors the status with the error text color when it is true and the muted color otherwise.</para>
    /// <para>Expected outcome: True only while editing with a refusal on show; false for progress lines and when there is no status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StatusIsError { get; init; }

    /// <summary>Whether the Join lobby button can be pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Stops a join with an address that does not parse or a password that is too long, or while a connection is already under way.</para>
    /// <para>When to use: <see cref="JoinModel.Of"/> sets it; the join screen disables the button when it is false.</para>
    /// <para>Expected outcome: True only in <see cref="JoinPhase.Editing"/> with a parsable address and a password of at most <see cref="JoinModel.MaxPassword"/> characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanJoin { get; init; }

    /// <summary>The label of the join button.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the button's wording with the rest of the panel's text.</para>
    /// <para>When to use: <see cref="JoinModel.Of"/> sets it to <see cref="JoinModel.JoinLabel"/>; the join screen puts it on the button.</para>
    /// <para>Expected outcome: Always "Join lobby".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string JoinLabel { get; init; }

    /// <summary>Whether the name, address and password fields can be edited.</summary>
    /// <remarks>
    /// <para>Purpose: Locks the form while a connection is under way, so what is sent matches what is shown.</para>
    /// <para>When to use: <see cref="JoinModel.Of"/> sets it; the join screen sets each field's editable flag from it.</para>
    /// <para>Expected outcome: True only in <see cref="JoinPhase.Editing"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool FieldsEditable { get; init; }

    /// <summary>Whether the Cancel button is shown, which it is while a connection is under way.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the player stop a connection, sign-in or reconnect.</para>
    /// <para>When to use: <see cref="JoinModel.Of"/> sets it; the join screen shows the Cancel button when it is true.</para>
    /// <para>Expected outcome: True in every stage but <see cref="JoinPhase.Editing"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanCancel { get; init; }
}
