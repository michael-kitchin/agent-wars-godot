namespace AgentWars.Core.Maps;

/// <summary>A home region that a side may start in.</summary>
/// <remarks>
/// <para>Purpose: Carries one row of a regional manifest.</para>
/// <para>When to use: Read it from a <see cref="RegionManifest"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The ID that a match stores.</param>
/// <param name="DisplayName">The name to show.</param>
public sealed record SideGroup(string Id, string DisplayName);
