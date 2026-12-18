namespace AgentWars.Host.Recording;

/// <summary>The type of a record that could not be written.</summary>
/// <remarks>
/// <para>Purpose: The payload of a <c>record_failed</c> event that takes the place of an exchange that still held the key.</para>
/// <para>When to use: By the recorder, never with any of the lost text.</para>
/// <para>Expected outcome: Has the same shape as the failed record that the storage writes itself.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="LostType">The type of the record that was not written.</param>
public sealed record LostRecordFacts(string LostType);
