namespace AgentWars.Presentation.Map;

/// <summary>The kinds of line that lie over the ground of the map.</summary>
/// <remarks>
/// <para>Purpose: Each kind has its own style and its own zoom levels, so the map names them instead of passing colors around.</para>
/// <para>When to use: To look up a style, or to say which lines a level of zoom shows.</para>
/// <para>Expected outcome: One value for each kind of line the map draws.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum GroundLineKind
{
    /// <summary>The line where land meets sea.</summary>
    Coastline,

    /// <summary>The border between two countries.</summary>
    NationalBorder,

    /// <summary>A national border that two countries do not agree on.</summary>
    DisputedNationalBorder,

    /// <summary>The border between two states or provinces of one country.</summary>
    StateBorder,

    /// <summary>A state border that is in dispute. It looks like a state border.</summary>
    DisputedStateBorder,

    /// <summary>A road.</summary>
    Road,

    /// <summary>A railway.</summary>
    Railway,
}
