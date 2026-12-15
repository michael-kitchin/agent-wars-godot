namespace AgentWars.Presentation.Commanders;

/// <summary>What a change of a commander's popover asks the host to do.</summary>
/// <remarks>
/// <para>Purpose: Says which parts of a commander changed, so the client sends the host only what it needs. A change of the model, the effort, the provider or the key replaces the seat's model. A change of the doctrine or the nickname only describes the seat and never cancels planning.</para>
/// <para>When to use: By the client when the popover of a card reports a change during a match.</para>
/// <para>Expected outcome: An immutable value. The reference cancels a seat's planning on a change of the provider, and does not on a nickname.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Setup">Whether the model, effort, provider or key changed.</param>
/// <param name="Doctrine">Whether the doctrine changed.</param>
/// <param name="Nickname">Whether the nickname changed.</param>
public readonly record struct CommanderChange(bool Setup, bool Doctrine, bool Nickname)
{
    /// <summary>Whether nothing changed.</summary>
    /// <remarks>
    /// <para>Purpose: A popover can report a choice that equals the old one.</para>
    /// <para>When to use: Before sending anything.</para>
    /// <para>Expected outcome: True when all three parts are false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsNone => !Setup && !Doctrine && !Nickname;

    /// <summary>Compares two choices of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the parts that changed.</para>
    /// <para>When to use: When the popover reports a choice.</para>
    /// <para>Expected outcome: The model, effort, provider and key flag decide Setup. Identifiers compare as written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The choice the seat had.</param>
    /// <param name="after">The choice that the popover reports.</param>
    /// <returns>The change.</returns>
    public static CommanderChange Between(CommanderChoice before, CommanderChoice after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        return new CommanderChange(
            !string.Equals(before.ModelId, after.ModelId, StringComparison.Ordinal) || !string.Equals(before.Effort, after.Effort, StringComparison.Ordinal) || before.Sort != after.Sort || before.HasKey != after.HasKey,
            before.Doctrine != after.Doctrine,
            !string.Equals(before.Nickname, after.Nickname, StringComparison.Ordinal));
    }
}
