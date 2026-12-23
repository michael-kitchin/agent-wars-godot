using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Tells whether one of the map's visual effects is on.</summary>
/// <remarks>
/// <para>Purpose: An effect is off when the <c>effects-off=</c> launch option names it, or when the player switched it off in Settings. The launch option wins for the run, so a measurement stays reproducible, and the Settings row of such an effect is locked. It holds no game state.</para>
/// <para>When to use: Ask <see cref="IsOn"/> where an effect is made or shown, and leave the effect out when the answer is no. A layer that shows an effect listens to <see cref="Changed"/> and applies a change without a reload.</para>
/// <para>Expected outcome: True for every effect unless the launch option or the saved choice names it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LookSwitches
{
    /// <summary>The effects that the launch options switched off, read on first use.</summary>
    private static readonly Lazy<IReadOnlySet<LookEffect>> Off = new(() => MapLaunchOptions.Parse(OS.GetCmdlineUserArgs()).EffectsOff);

    /// <summary>The effects that the player switched off in Settings.</summary>
    private static EffectSet _saved;

    /// <summary>Raised on the main thread after the saved choice changed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets each layer show or hide its effect at once.</para>
    /// <para>When to use: A layer subscribes while it is alive.</para>
    /// <para>Expected outcome: Raised once for each change of the saved set, never for the same set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static event Action? Changed;

    /// <summary>Tells whether an effect is on.</summary>
    /// <remarks>
    /// <para>Purpose: The one question that every effect asks.</para>
    /// <para>When to use: When an effect is made or shown, and not each frame unless the answer is cheap.</para>
    /// <para>Expected outcome: False when <c>effects-off=</c> or the saved choice names the effect.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="effect">The effect.</param>
    public static bool IsOn(LookEffect effect) => EffectSet.IsOn(effect, Off.Value, _saved);

    /// <summary>Tells whether the launch option switched an effect off for this run.</summary>
    /// <remarks>
    /// <para>Purpose: Settings locks such a row, and work that is only worth preparing for an effect that can still be switched on is skipped for it.</para>
    /// <para>When to use: By the Settings page, and by loaders that prepare data for an effect.</para>
    /// <para>Expected outcome: True only when <c>effects-off=</c> names the effect.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="effect">The effect.</param>
    public static bool LaunchedOff(LookEffect effect) => Off.Value.Contains(effect);

    /// <summary>Takes the saved choice.</summary>
    /// <remarks>
    /// <para>Purpose: The settings call it when they are read and when they change.</para>
    /// <para>When to use: On the main thread.</para>
    /// <para>Expected outcome: <see cref="Changed"/> is raised when the set differs from the last one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="saved">The effects that the player switched off.</param>
    public static void Use(EffectSet saved)
    {
        if (saved == _saved)
        {
            return;
        }

        _saved = saved;
        Changed?.Invoke();
    }
}
