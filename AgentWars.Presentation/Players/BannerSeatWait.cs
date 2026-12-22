using System.Collections.Immutable;

namespace AgentWars.Presentation.Players;

/// <summary>The seats that a loaded match waits for.</summary>
/// <remarks>
/// <para>Purpose: Carries the names of the open seats and whether this client may hand them to an AI commander, for the banner.</para>
/// <para>When to use: Built by <see cref="BannersFeed"/>, read by <see cref="MatchBanners"/>.</para>
/// <para>Expected outcome: An immutable record with at least one name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Names">The side of each seat that the host would hand over, as its home name or "seat N".</param>
/// <param name="YouControl">Whether this client is the player in control, who has the Give to AI button.</param>
public sealed record BannerSeatWait(ImmutableArray<string> Names, bool YouControl);
