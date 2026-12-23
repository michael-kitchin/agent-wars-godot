using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Settings;

/// <summary>How fast Q and E turn the camera.</summary>
/// <remarks>
/// <para>Purpose: The three values of the Rotation speed setting.</para>
/// <para>When to use: In <see cref="ClientPreferences"/>.</para>
/// <para>Expected outcome: <see cref="RotationSteps"/> gives the degrees per second of each.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum RotationSpeed
{
    /// <summary>Half of Normal.</summary>
    Slow,

    /// <summary>The speed that the camera always had.</summary>
    Normal,

    /// <summary>Twice Normal.</summary>
    Fast,
}

/// <summary>How the window is shown.</summary>
/// <remarks>
/// <para>Purpose: The three values of the Window setting.</para>
/// <para>When to use: In <see cref="ClientPreferences"/>.</para>
/// <para>Expected outcome: The client maps each to an engine window mode.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum WindowChoice
{
    /// <summary>An ordinary window.</summary>
    Windowed,

    /// <summary>A window with no border that covers the screen.</summary>
    Borderless,

    /// <summary>Exclusive full screen.</summary>
    FullScreen,
}

/// <summary>Whether the map and the panels keep still.</summary>
/// <remarks>
/// <para>Purpose: The three values of the Reduce motion setting.</para>
/// <para>When to use: In <see cref="ClientPreferences"/>, through <see cref="ReducedMotion.IsOn"/>.</para>
/// <para>Expected outcome: System follows what the operating system asks for.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum MotionChoice
{
    /// <summary>Follows the operating system's setting.</summary>
    System,

    /// <summary>Reduced, whatever the system asks.</summary>
    Reduced,

    /// <summary>Full motion, whatever the system asks.</summary>
    Full,
}

/// <summary>The player's own choices for this computer.</summary>
/// <remarks>
/// <para>Purpose: Holds the display, camera and sound settings that last between runs and never change a match.</para>
/// <para>When to use: The client loads one at start and saves a changed copy.</para>
/// <para>Expected outcome: Defaults are rotation on at Normal, both chimes on, volume 70, a window, default relief, the default palette, motion as the system asks, and every map effect on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ClientPreferences
{
    /// <summary>The height scale of the terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the height scale of the terrain.</para>
    /// <para>When to use: Set it when a <see cref="ClientPreferences"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReliefExaggeration Relief { get; init; } = ReliefExaggeration.Default;

    /// <summary>Whether Q and E turn the camera.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether Q and E turn the camera.</para>
    /// <para>When to use: Set it when a <see cref="ClientPreferences"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool RotationOn { get; init; } = true;

    /// <summary>How fast they turn it.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how fast they turn it.</para>
    /// <para>When to use: Set it when a <see cref="ClientPreferences"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RotationSpeed RotationSpeed { get; init; } = RotationSpeed.Normal;

    /// <summary>Whether a chime plays when Ready becomes usable.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a chime plays when Ready becomes usable.</para>
    /// <para>When to use: Set it when a <see cref="ClientPreferences"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ReadyChime { get; init; } = true;

    /// <summary>Whether a double chime plays when the match ends.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a double chime plays when the match ends.</para>
    /// <para>When to use: Set it when a <see cref="ClientPreferences"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool EndChime { get; init; } = true;

    /// <summary>The chime volume, 0 to 100.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the chime volume, 0 to 100.</para>
    /// <para>When to use: Set it when a <see cref="ClientPreferences"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Volume { get; init; } = 70;

    /// <summary>How the window is shown.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how the window is shown.</para>
    /// <para>When to use: Set it when a <see cref="ClientPreferences"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public WindowChoice Window { get; init; } = WindowChoice.Windowed;

    /// <summary>The nickname that the new-game screen starts with.</summary>
    /// <remarks>
    /// <para>Purpose: The player's name for their own side, kept between runs under the player section of the settings file.</para>
    /// <para>When to use: Read when the new-game screen opens, and saved when the player keeps one.</para>
    /// <para>Expected outcome: Empty when none was kept, which the game calls Human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Nickname { get; init; } = string.Empty;

    /// <summary>The commanders of the last game, as text.</summary>
    /// <remarks>
    /// <para>Purpose: The model, effort, provider, doctrine and nickname of each AI row of the last match, and the model picked last. It never holds a key.</para>
    /// <para>When to use: Read when the new-game screen opens, and saved when a match starts.</para>
    /// <para>Expected outcome: Empty until a match was started on this computer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string LastGame { get; init; } = string.Empty;

    /// <summary>Whether Ready offers a list of battles that the player may fight.</summary>
    /// <remarks>
    /// <para>Purpose: The game menu's "Offer tactical battles" tick, kept for the next run. A file without it reads as on, as the reference's checkbox starts.</para>
    /// <para>When to use: Read by the game menu and sent to the host.</para>
    /// <para>Expected outcome: True by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OfferBattles { get; init; } = true;

    /// <summary>The name of the map palette.</summary>
    /// <remarks>
    /// <para>Purpose: The Map palette setting of This computer, kept for the next run. A change takes force at once on every map on screen, or when a running load ends.</para>
    /// <para>When to use: Read when the client starts and when the setting changes.</para>
    /// <para>Expected outcome: The default palette's name unless the player chose another. A <c>palette=</c> launch option wins for that run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string PaletteName { get; init; } = MapPalettes.Default.Name;

    /// <summary>Whether motion is reduced.</summary>
    /// <remarks>
    /// <para>Purpose: The Reduce motion setting of This computer. It applies at once.</para>
    /// <para>When to use: Read through <see cref="ReducedMotion.IsOn"/> whenever a slide or a frame needs it.</para>
    /// <para>Expected outcome: System unless the player chose otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MotionChoice Motion { get; init; } = MotionChoice.System;

    /// <summary>The folder of the last game that the player saved or opened outside the automatic saves.</summary>
    /// <remarks>
    /// <para>Purpose: The Save and Open dialogs start there, as the reference's do.</para>
    /// <para>When to use: Read when a file dialog opens, and set after a manual save or open.</para>
    /// <para>Expected outcome: Empty until a file has been saved or opened. A folder that no longer exists is ignored by the dialogs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string SaveFolder { get; init; } = string.Empty;

    /// <summary>The map's visual effects that the player switched off.</summary>
    /// <remarks>
    /// <para>Purpose: The MAP EFFECTS rows of Settings. Every effect is on by default.</para>
    /// <para>When to use: When Settings builds its rows and when a layer asks whether an effect is on.</para>
    /// <para>Expected outcome: An empty set until the player switches one off. The set compares by its members.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public EffectSet EffectsOff { get; init; }

    /// <summary>The volume of a new file.</summary>
    public const int DefaultVolume = 70;

    /// <summary>The volume kept inside 0 to 100.</summary>
    /// <remarks>
    /// <para>Purpose: A hand-edited file cannot give a volume outside the slider.</para>
    /// <para>When to use: Read the volume through it when it plays.</para>
    /// <para>Expected outcome: 0 to 100.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int ClampedVolume => Math.Clamp(Volume, 0, 100);
}
