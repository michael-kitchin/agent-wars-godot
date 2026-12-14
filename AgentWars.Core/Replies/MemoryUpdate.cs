namespace AgentWars.Core.Replies;

/// <summary>One write or delete of the model's strategic memory.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>MemoryUpdateItem</c>.</para>
/// <para>When to use: Read from <see cref="ParsedReply.MemoryUpdates"/>.</para>
/// <para>Expected outcome: A write has content, and a tier when the model named one. A delete has only the key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Write">True for a write, false for a delete.</param>
/// <param name="Key">The key.</param>
/// <param name="Content">The text of a write, empty for a delete.</param>
/// <param name="Tier">The tier, <c>persistent</c> or <c>stored</c>, or null when the model named none.</param>
public sealed record MemoryUpdate(bool Write, string Key, string Content, string? Tier);
