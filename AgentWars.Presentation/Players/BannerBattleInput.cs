using System.Collections.Immutable;

namespace AgentWars.Presentation.Players;

/// <summary>Another player's battle, as a banner needs it.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="BattleBannerText"/> and <see cref="MatchBanners"/>.</para>
/// <para>When to use: Built by the client's adapter.</para>
/// <para>Expected outcome: An immutable record. The hex is not in it, because a banner never names the hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Sides">The names of the sides fighting.</param>
/// <param name="Continent">The continent the battle is on, or null.</param>
/// <param name="Turn">The turn that waits for the battle.</param>
/// <param name="CanWatch">Whether this seat sees the battle's hex.</param>
public sealed record BannerBattleInput(ImmutableArray<string> Sides, string? Continent, int Turn, bool CanWatch);
