namespace AgentWars.Presentation.Network;

/// <summary>Everything the join screen shows, worked out.</summary>
/// <remarks>
/// <para>Purpose: The labels, problems, notes and button states of the join panel, so the screen only draws them.</para>
/// <para>When to use: Built by <see cref="JoinModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record. A problem is null when the field is fine or still empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">The panel's title.</param>
/// <param name="NameHint">The note about the name.</param>
/// <param name="AddressProblem">What is wrong with the address, or null.</param>
/// <param name="PasswordProblem">What is wrong with the password, or null.</param>
/// <param name="KeyNote">The note that joining needs no OpenRouter key.</param>
/// <param name="Warning">The connection warning.</param>
/// <param name="Status">The line about the connection or the last refusal, or null.</param>
/// <param name="StatusIsError">Whether the status is a failure.</param>
/// <param name="CanJoin">Whether the Join button works.</param>
/// <param name="JoinLabel">The button's label.</param>
/// <param name="FieldsEditable">Whether the fields can be edited.</param>
/// <param name="CanCancel">Whether Cancel is shown, which is while a connection is under way.</param>
public sealed record JoinView(
    string Title,
    string NameHint,
    string? AddressProblem,
    string? PasswordProblem,
    string KeyNote,
    string Warning,
    string? Status,
    bool StatusIsError,
    bool CanJoin,
    string JoinLabel,
    bool FieldsEditable,
    bool CanCancel);
