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
    /// <summary>What it is about.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what it is about.</para>
    /// <para>When to use: Set it when a <see cref="Banner"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BannerKind Kind { get; init; }

    /// <summary>The bold first sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the bold first sentence.</para>
    /// <para>When to use: Set it when a <see cref="Banner"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Title { get; init; }

    /// <summary>The rest.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the rest.</para>
    /// <para>When to use: Set it when a <see cref="Banner"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Text { get; init; }

    /// <summary>What its button does.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what its button does.</para>
    /// <para>When to use: Set it when a <see cref="Banner"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BannerAction Action { get; init; }

    /// <summary>The button's label, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the button's label, or null.</para>
    /// <para>When to use: Set it when a <see cref="Banner"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? ActionLabel { get; init; }

    /// <summary>Its weight.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies its weight.</para>
    /// <para>When to use: Set it when a <see cref="Banner"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BannerTone Tone { get; init; }

    /// <summary>Whether it is also written to Reports.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether it is also written to Reports.</para>
    /// <para>When to use: Set it when a <see cref="Banner"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool FiledInReports { get; init; }
}
