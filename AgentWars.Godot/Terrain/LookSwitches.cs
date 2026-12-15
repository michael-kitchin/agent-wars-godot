using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Tells whether one of the map's visual effects is on.</summary>
/// <remarks>
/// <para>Purpose: <c>effects-off=</c> switches effects off so that each can be measured against the same build. This reads the option once and answers for every effect. It is for measuring and holds no game state.</para>
/// <para>When to use: Ask <see cref="IsOn"/> where an effect is made, and leave the effect out when the answer is no.</para>
/// <para>Expected outcome: True for every effect unless the launch option names it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LookSwitches
{
    /// <summary>The effects that the launch options switched off, read on first use.</summary>
    private static readonly Lazy<IReadOnlySet<LookEffect>> Off = new(() => MapLaunchOptions.Parse(OS.GetCmdlineUserArgs()).EffectsOff);

    /// <summary>Tells whether an effect is on.</summary>
    /// <remarks>
    /// <para>Purpose: The one question that every effect asks.</para>
    /// <para>When to use: When an effect is made, and not each frame.</para>
    /// <para>Expected outcome: False only when <c>effects-off=</c> names the effect.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="effect">The effect.</param>
    public static bool IsOn(LookEffect effect) => !Off.Value.Contains(effect);
}
