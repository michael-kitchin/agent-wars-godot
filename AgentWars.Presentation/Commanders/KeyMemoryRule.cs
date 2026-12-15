namespace AgentWars.Presentation.Commanders;

/// <summary>What the client does with the remembered key when a match starts.</summary>
/// <remarks>
/// <para>Purpose: The reference writes the first AI row's key when a match starts, and forgets it when that row has none. Typing or clearing a key and leaving without a start changes nothing on disk.</para>
/// <para>When to use: When a match has started from the new-game screen.</para>
/// <para>Expected outcome: Save when the first AI row has a key, Forget when it has none, and Keep when the match has no AI row.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum KeyMemoryAction
{
    /// <summary>Leave the file as it is.</summary>
    Keep,

    /// <summary>Write the first AI row's key.</summary>
    Save,

    /// <summary>Delete the remembered key.</summary>
    Forget,
}

/// <summary>Decides the <see cref="KeyMemoryAction"/>.</summary>
/// <remarks>
/// <para>Purpose: A plain rule that a test can read, apart from the file and from the key.</para>
/// <para>When to use: By the client after a successful start.</para>
/// <para>Expected outcome: One action.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class KeyMemoryRule
{
    /// <summary>Chooses what to do after a start.</summary>
    /// <remarks>
    /// <para>Purpose: Maps whether the match has an AI row and whether its first one has a key to an action.</para>
    /// <para>When to use: After a successful start.</para>
    /// <para>Expected outcome: Keep, Save or Forget.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasAiRow">Whether the match has an AI row.</param>
    /// <param name="firstAiRowHasKey">Whether the first AI row has a key.</param>
    public static KeyMemoryAction AfterStart(bool hasAiRow, bool firstAiRowHasKey) =>
        !hasAiRow ? KeyMemoryAction.Keep : firstAiRowHasKey ? KeyMemoryAction.Save : KeyMemoryAction.Forget;
}
