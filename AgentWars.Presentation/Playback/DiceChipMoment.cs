namespace AgentWars.Presentation.Playback;

/// <summary>A dice chip at one moment.</summary>
/// <remarks>
/// <para>Purpose: Pairs a chip with how solid it is now.</para>
/// <para>When to use: Read from <see cref="PlaybackMoment.Chips"/>.</para>
/// <para>Expected outcome: Only chips with an opacity above zero are listed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Chip">The chip.</param>
/// <param name="Opacity">How solid it is, above 0 and up to 1.</param>
public sealed record DiceChipMoment(DiceChip Chip, double Opacity);
