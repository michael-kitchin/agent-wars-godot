namespace AgentWars.Presentation.Lobby;

/// <summary>What the Sight cues checkbox shows, given the fog of war choice.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sightCuesAfterFogChange</c> and its tip. With Fog of war off nothing is hidden, so the box is shown unchecked and disabled, and the choice is kept in <see cref="LobbyOptions.SightCues"/> until fog comes back.</para>
/// <para>When to use: By the Game Options popover and the Match tab, to draw the box.</para>
/// <para>Expected outcome: A value with equality.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Checked">Whether the box shows a check.</param>
/// <param name="Disabled">Whether the player cannot change it.</param>
/// <param name="Tip">The tip the box carries.</param>
public readonly record struct SightCuesFogRule(bool Checked, bool Disabled, string Tip)
{
    /// <summary>The tip while fog of war is off, from the reference.</summary>
    public const string FogOffTip = "Sight cues need Fog of war. Check Fog of war to use them.";

    /// <summary>The tip of the Sight cues box, from the reference.</summary>
    public const string UsualTip = "Leave this checked to start each turn's playback with lines from each AI commander's units to the units they could see when they planned. This applies only while you are observing.";

    /// <summary>Works out the box.</summary>
    /// <remarks>
    /// <para>Purpose: Fog off locks the box off, and the chosen value comes back with fog.</para>
    /// <para>When to use: Whenever the box is drawn.</para>
    /// <para>Expected outcome: Unchecked, disabled and tipped with the fog sentence when fog is off, and the chosen value, enabled and with the usual tip otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fogOn">Whether fog of war is on.</param>
    /// <param name="chosen">The value the player chose.</param>
    /// <returns>The box.</returns>
    public static SightCuesFogRule Of(bool fogOn, bool chosen) =>
        fogOn ? new SightCuesFogRule(chosen, false, UsualTip) : new SightCuesFogRule(false, true, FogOffTip);
}
