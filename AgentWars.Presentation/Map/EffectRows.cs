using System.Collections.Immutable;

namespace AgentWars.Presentation.Map;

/// <summary>One row of the MAP EFFECTS group of Settings.</summary>
/// <param name="Effect">The effect that the row switches.</param>
/// <param name="Label">The row's plain label.</param>
/// <param name="Tip">What the effect draws.</param>
public sealed record EffectRow(LookEffect Effect, string Label, string Tip);

/// <summary>The rows of the MAP EFFECTS group of Settings.</summary>
/// <remarks>
/// <para>Purpose: One list of the effects that the player can switch, with the words of each row, so the page and the tests read the same texts. <see cref="LookEffect.Warmup"/> is a loading aid and not a look, so it has no row.</para>
/// <para>When to use: By the Settings tab, and by <see cref="EffectSet.Parse"/>.</para>
/// <para>Expected outcome: One row for each look, in the order of <see cref="LookEffect"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class EffectRows
{
    /// <summary>The tip that a row shows while the launch option has switched the effect off.</summary>
    public const string LockedTip = "Switched off for this run by the effects-off launch option.";

    /// <summary>The sentence that a row of a moving effect adds to its tip.</summary>
    private const string MotionNote = " Reduce motion also stops it.";

    /// <summary>The rows.</summary>
    public static ImmutableArray<EffectRow> All { get; } =
    [
        new(LookEffect.Hints, "Terrain hints", "Draws the small dunes, rocks, grass tufts, ice floes and reeds on the ground. Trees stay."),
        new(LookEffect.Blocks, "Urban blocks and rubble", "Draws small blocks on the cities that stand in a match, broken pieces on the ones that fell, streets under both, and lights on the tall blocks."),
        new(LookEffect.Glow, "Border glow", "Each side's color glows inward along the edges of its territory."),
        new(LookEffect.Shallow, "Shallow water", "Draws a lighter band of sea along the coasts."),
        new(LookEffect.Glint, "Sea glint", "Draws the sun's highlight on the water."),
        new(LookEffect.Waves, "Waves", "Draws waves on the sea at the closest view."),
        new(LookEffect.Shadows, "Shadows", "Softens the edges of the shadows. The shadows themselves stay."),
        new(LookEffect.Season, "Seasonal light", "Tints the light with the season, cool in winter and amber in autumn. Reduce motion makes it change at once."),
        new(LookEffect.Ssao, "Ambient occlusion", "Darkens the ground where it meets other ground, as in valleys and at the feet of trees. It needs the Forward+ renderer."),
        new(LookEffect.Materials, "Ground materials", "Gives each kind of ground its own pattern instead of one flat color."),
        new(LookEffect.Dimming, "Out of sight dimming", "Explored hexes that you cannot see now are darker."),
        new(LookEffect.Haze, "Haze", "Fades the far part of the map toward a pale blue."),
        new(LookEffect.MarkMotion, "Mark motion", "Moves the combat and loss marks." + MotionNote),
        new(LookEffect.LostCoins, "Lost pieces", "Shows a lost piece flashing, shrinking and sinking."),
        new(LookEffect.FrontLines, "Front lines", "Lights a flickering band where units of different sides stand in neighboring hexes." + MotionNote),
        new(LookEffect.RouteFlow, "Route flow", "Makes the march and ferry lines flow toward their targets." + MotionNote),
        new(LookEffect.Clouds, "Clouds", "Draws the patchy cloud that hangs under the pieces in rain and snow. Reduce motion holds it still."),
        new(LookEffect.Precipitation, "Falling rain and snow", "Draws rain and snow falling at the closest views." + MotionNote),
        new(LookEffect.Shimmer, "Heat shimmer", "Makes the air over hot ground shimmer at the closest views." + MotionNote),
        new(LookEffect.Miniature, "Miniature look", "Blurs the ground at the top and bottom of a tilted view."),
        new(LookEffect.Smoke, "Smoke", "Draws smoke rising from rubble at close views and glowing cinders on the heaps. Reduce motion slows the smoke and holds the glow steady."),
    ];
}
