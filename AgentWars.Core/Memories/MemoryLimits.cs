namespace AgentWars.Core.Memories;

/// <summary>The limits of a commander's memory.</summary>
/// <remarks>
/// <para>Purpose: Holds the numbers that the prompt text quotes.</para>
/// <para>When to use: Read by the prompt builders and, once ported, by the campaign and operation rules.</para>
/// <para>Expected outcome: Constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class MemoryLimits
{
    /// <summary>The most persistent notes a commander may keep</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int PersistentLimit = 5;

    /// <summary>The most stored notes a commander may keep</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 15.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int StoredLimit = 15;

    /// <summary>The longest key of a note</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 64.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int KeyMaxLength = 64;

    /// <summary>The longest content of a note</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 500.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int ContentMaxLength = 500;
}
