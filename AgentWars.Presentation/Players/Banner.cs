namespace AgentWars.Presentation.Players;

/// <summary>One banner of the strip at the top of the map.</summary>
/// <remarks>
/// <para>Purpose: The words, button and weight of one banner.</para>
/// <para>When to use: Built by <see cref="MatchBanners.Of"/>.</para>
/// <para>Expected outcome: An immutable record. Only a banner with <c>FiledInReports</c> goes to the Reports tab.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">What it is about.</param>
/// <param name="Title">The bold first sentence.</param>
/// <param name="Text">The rest.</param>
/// <param name="Action">What its button does.</param>
/// <param name="ActionLabel">The button's label, or null.</param>
/// <param name="Tone">Its weight.</param>
/// <param name="FiledInReports">Whether it is also written to Reports.</param>
public sealed record Banner(BannerKind Kind, string Title, string Text, BannerAction Action, string? ActionLabel, BannerTone Tone, bool FiledInReports);
