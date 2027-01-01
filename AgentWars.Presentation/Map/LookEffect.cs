namespace AgentWars.Presentation.Map;

/// <summary>One of the map's visual effects that can be switched off for measuring.</summary>
/// <remarks>
/// <para>Purpose: Each effect of the map's look (terrain, lighting, camera and units) costs frame time, and a run of two builds differs by more than one effect costs. Naming the effects lets <c>effects-off=</c> leave one out of the same build.</para>
/// <para>When to use: Parsed from the launch option, and asked through the client's switches wherever an effect is made.</para>
/// <para>Expected outcome: The lower-case name of each member is the name in the option.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LookEffect
{
    /// <summary>The terrain hints other than trees.</summary>
    Hints,

    /// <summary>The small blocks on standing urban cells.</summary>
    Blocks,

    /// <summary>The glow of each side's color along the edges of its territory.</summary>
    Glow,

    /// <summary>The lighter band of shallow water along coasts.</summary>
    Shallow,

    /// <summary>The sun's glint on the water.</summary>
    Glint,

    /// <summary>The waves at the closest view.</summary>
    Waves,

    /// <summary>The better shadows.</summary>
    Shadows,

    /// <summary>The tint that the season gives the light.</summary>
    Season,

    /// <summary>Screen-space ambient occlusion.</summary>
    Ssao,

    /// <summary>The ground materials.</summary>
    Materials,

    /// <summary>The darker look of explored hexes out of the seat's sight.</summary>
    Dimming,

    /// <summary>The haze toward the far edge of the view.</summary>
    Haze,

    /// <summary>The motion of the combat and loss marks.</summary>
    MarkMotion,

    /// <summary>The lost coins' flash, shrink, sink and burst.</summary>
    LostCoins,

    /// <summary>The neon lines on the edges where opposing units stand in neighboring hexes.</summary>
    FrontLines,

    /// <summary>The slow flow of march and ferry lines.</summary>
    RouteFlow,

    /// <summary>The cloud decks over rain and snow.</summary>
    Clouds,

    /// <summary>The falling rain and snow of the closest views.</summary>
    Precipitation,

    /// <summary>The shimmer of the air over heat at the closest views.</summary>
    Shimmer,

    /// <summary>The blur at the top and bottom of a tilted view.</summary>
    Miniature,

    /// <summary>The smoke over rubble and the glowing cinders of its heaps.</summary>
    Smoke,

    /// <summary>The warm-up of the coins behind the loading screen.</summary>
    Warmup,
}
