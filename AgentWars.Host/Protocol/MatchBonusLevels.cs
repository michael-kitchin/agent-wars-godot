using AgentWars.Core.Bonuses;

namespace AgentWars.Host.Protocol;

/// <summary>The four bonus levels of a match, without its starting month.</summary>
/// <remarks>
/// <para>Purpose: A change of the rules names the levels and leaves the starting month alone, which no option changes during a match.</para>
/// <para>When to use: In a <see cref="ChangeRulesRequest"/>.</para>
/// <para>Expected outcome: An immutable value. A level outside the enum is refused by the host.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Origin">The origin bonus.</param>
/// <param name="Terrain">The terrain bonus.</param>
/// <param name="Weather">The weather bonus.</param>
/// <param name="Tech">The tech bonus.</param>
public sealed record MatchBonusLevels(BonusLevel Origin, BonusLevel Terrain, BonusLevel Weather, BonusLevel Tech);
