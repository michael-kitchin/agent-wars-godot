

namespace AgentWars.Presentation.Lines;

/// <summary>One group of the border pack.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a group: its id and its levels of detail.</para>
/// <para>When to use: Only through <see cref="VectorPackReader"/>.</para>
/// <para>Expected outcome: The fields as stored.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The group's id, one of <c>country</c>, <c>country_disputed</c>, <c>state</c> and <c>state_disputed</c>.</param>
/// <param name="Lods">The levels of detail.</param>
public sealed record BorderGroupJson(string Id, List<BorderLodJson> Lods);
