using AgentWars.Core.Memories;

namespace AgentWars.Core.Storage;

/// <summary>Names the stored text of the memory enums.</summary>
/// <remarks>
/// <para>Purpose: The match file keeps the reference's lower case names, and a few of them contain underscores.</para>
/// <para>When to use: When a memory table or a config value is written or read.</para>
/// <para>Expected outcome: Both directions of every conversion, with <see cref="MatchStorageException"/> for an unknown name when a row is read.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MemoryText
{
    /// <summary>Writes the stored name of a tier.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the <c>tier</c> column of the reference.</para>
    /// <para>When to use: When a note is written.</para>
    /// <para>Expected outcome: <c>stored</c> or <c>persistent</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tier">The tier.</param>
    public static string Of(MemoryTier tier) => Lower(tier);

    /// <summary>Reads a stored tier name.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(MemoryTier)"/>.</para>
    /// <para>When to use: When a note is read.</para>
    /// <para>Expected outcome: The tier.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for an unknown name.</para>
    /// </remarks>
    /// <param name="text">The stored text.</param>
    public static MemoryTier ParseTier(string text) => ParseLower<MemoryTier>(text, "tier");

    /// <summary>Writes the stored name of a loss cause.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the <c>cause</c> column of the reference.</para>
    /// <para>When to use: When a loss event is written.</para>
    /// <para>Expected outcome: <c>direct_fire</c>, <c>return_fire</c> or <c>melee_or_other</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cause">The cause.</param>
    public static string Of(LossEventCause cause) => cause switch
    {
        LossEventCause.DirectFire => "direct_fire",
        LossEventCause.ReturnFire => "return_fire",
        _ => "melee_or_other",
    };

    /// <summary>Reads a stored loss cause.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(LossEventCause)"/>.</para>
    /// <para>When to use: When a loss event is read.</para>
    /// <para>Expected outcome: The cause.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for an unknown name.</para>
    /// </remarks>
    /// <param name="text">The stored text.</param>
    public static LossEventCause ParseCause(string text) => Enum.GetValues<LossEventCause>().Where(cause => string.Equals(Of(cause), text, StringComparison.Ordinal)).Cast<LossEventCause?>().FirstOrDefault()
        ?? throw new MatchStorageException("The match file holds an unknown loss cause: " + text);

    /// <summary>Writes the lower case name of an enum value.</summary>
    /// <remarks>
    /// <para>Purpose: Every other memory enum is stored as its lower case name.</para>
    /// <para>When to use: When a config value is written.</para>
    /// <para>Expected outcome: The name in lower case with the invariant culture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The value.</param>
    public static string Lower<T>(T value) where T : struct, Enum => value.ToString().ToLowerInvariant();

    /// <summary>Reads a lower case enum name without throwing.</summary>
    /// <remarks>
    /// <para>Purpose: The config readers drop a bad entry instead of failing the whole file, as the reference does.</para>
    /// <para>When to use: When a config value is read.</para>
    /// <para>Expected outcome: The value, or null when the text names no member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text to read.</param>
    public static T? TryParseLower<T>(string? text) where T : struct, Enum =>
        Enum.GetValues<T>().Cast<T?>().FirstOrDefault(value => value is { } known && string.Equals(Lower(known), text, StringComparison.Ordinal));

    /// <summary>Reads a lower case enum name from a table column.</summary>
    /// <remarks>
    /// <para>Purpose: A table is written by this program, so an unknown name means a damaged file.</para>
    /// <para>When to use: When a table row is read.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for an unknown name.</para>
    /// </remarks>
    /// <param name="text">The stored text.</param>
    /// <param name="kind">What the text names, for the message.</param>
    private static T ParseLower<T>(string text, string kind) where T : struct, Enum =>
        TryParseLower<T>(text) ?? throw new MatchStorageException($"The match file holds an unknown {kind}: {text}");
}
