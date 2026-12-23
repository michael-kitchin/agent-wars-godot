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
    /// <summary>The panel's title.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the panel's title.</para>
    /// <para>When to use: Set it when a <see cref="JoinView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Title { get; init; }

    /// <summary>The note about the name.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the note about the name.</para>
    /// <para>When to use: Set it when a <see cref="JoinView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string NameHint { get; init; }

    /// <summary>What is wrong with the address, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what is wrong with the address, or null.</para>
    /// <para>When to use: Set it when a <see cref="JoinView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? AddressProblem { get; init; }

    /// <summary>What is wrong with the password, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what is wrong with the password, or null.</para>
    /// <para>When to use: Set it when a <see cref="JoinView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? PasswordProblem { get; init; }

    /// <summary>The note that joining needs no OpenRouter key.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the note that joining needs no OpenRouter key.</para>
    /// <para>When to use: Set it when a <see cref="JoinView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string KeyNote { get; init; }

    /// <summary>The connection warning.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the connection warning.</para>
    /// <para>When to use: Set it when a <see cref="JoinView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Warning { get; init; }

    /// <summary>The line about the connection or the last refusal, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the line about the connection or the last refusal, or null.</para>
    /// <para>When to use: Set it when a <see cref="JoinView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Status { get; init; }

    /// <summary>Whether the status is a failure.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the status is a failure.</para>
    /// <para>When to use: Set it when a <see cref="JoinView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StatusIsError { get; init; }

    /// <summary>Whether the Join button works.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the Join button works.</para>
    /// <para>When to use: Set it when a <see cref="JoinView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanJoin { get; init; }

    /// <summary>The button's label.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the button's label.</para>
    /// <para>When to use: Set it when a <see cref="JoinView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string JoinLabel { get; init; }

    /// <summary>Whether the fields can be edited.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the fields can be edited.</para>
    /// <para>When to use: Set it when a <see cref="JoinView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool FieldsEditable { get; init; }

    /// <summary>Whether Cancel is shown, which is while a connection is under way.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether Cancel is shown, which is while a connection is under way.</para>
    /// <para>When to use: Set it when a <see cref="JoinView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanCancel { get; init; }
}
