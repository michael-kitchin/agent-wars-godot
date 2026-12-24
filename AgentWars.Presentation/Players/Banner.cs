namespace AgentWars.Presentation.Players;

/// <summary>One banner of the strip at the top of the map.</summary>
/// <remarks>
/// <para>Purpose: The words, button and weight of one banner.</para>
/// <para>When to use: Built by <see cref="MatchBanners.Of"/>.</para>
/// <para>Expected outcome: An immutable record. Only a banner with <c>FiledInReports</c> goes to the Reports tab.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record Banner
{
    /// <summary>What the banner is about.</summary>
    /// <remarks>
    /// <para>Purpose: Tells banners apart, so the strip names each card and tests can find one.</para>
    /// <para>When to use: <see cref="MatchBanners.Of"/> sets it; <c>BannerStrip</c> names the card after it.</para>
    /// <para>Expected outcome: One <see cref="BannerKind"/>, such as a lost connection, a pause, a dropped player, a low clock or a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BannerKind Kind { get; init; }

    /// <summary>The bold first sentence of the banner.</summary>
    /// <remarks>
    /// <para>Purpose: States the news in one sentence, and identifies a filed banner so it is written to Reports once.</para>
    /// <para>When to use: <see cref="MatchBanners.Of"/> sets it; <c>BannerStrip</c> draws it in bold, and <c>MatchWaiting</c> files it with <see cref="Text"/> and remembers which titles it filed.</para>
    /// <para>Expected outcome: A full sentence that ends with a period; never empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Title { get; init; }

    /// <summary>The sentences of the banner after the bold title.</summary>
    /// <remarks>
    /// <para>Purpose: Explains what the news means for the player or what happens next.</para>
    /// <para>When to use: <see cref="MatchBanners.Of"/> sets it; <c>BannerStrip</c> draws it after the title.</para>
    /// <para>Expected outcome: One or more sentences; never empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Text { get; init; }

    /// <summary>What the banner's button does.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the client which command to run when the button is pressed.</para>
    /// <para>When to use: <see cref="MatchBanners.Of"/> sets it; <c>BannerStrip</c> raises it when the button is pressed, and lets clicks through a card whose action is <see cref="BannerAction.None"/>.</para>
    /// <para>Expected outcome: <see cref="BannerAction.None"/> means no button; any other value names the command of the button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BannerAction Action { get; init; }

    /// <summary>The label of the banner's button, or null when it has no button.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the button's wording, and decides whether a button is drawn at all.</para>
    /// <para>When to use: <see cref="MatchBanners.Of"/> sets it together with <see cref="Action"/>; <c>BannerStrip</c> adds a button only when it is not null.</para>
    /// <para>Expected outcome: The button's label; null exactly when <see cref="Action"/> is <see cref="BannerAction.None"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? ActionLabel { get; init; }

    /// <summary>How urgent the banner is.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the color of the dot at the start of the banner.</para>
    /// <para>When to use: <see cref="MatchBanners.Of"/> sets it; <c>BannerStrip</c> colors the dot from it.</para>
    /// <para>Expected outcome: <see cref="BannerTone.Alert"/> for a lost connection, an ended connection or a dropped player; <see cref="BannerTone.Warning"/> for pauses, loaded seats and a low clock; <see cref="BannerTone.Info"/> for the notice that the match resumed and for battles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BannerTone Tone { get; init; }

    /// <summary>Whether the banner is also written to Reports.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a record in Reports of news that the player could miss when the banner goes away.</para>
    /// <para>When to use: <see cref="MatchBanners.Of"/> sets it; <c>MatchWaiting</c> files each banner with it true once while the banner stays up.</para>
    /// <para>Expected outcome: True only for the banner of players who lost connection; false for every other banner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool FiledInReports { get; init; }
}
