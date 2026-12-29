namespace AgentWars.Presentation.Map;

/// <summary>Colors of the map that no palette changes.</summary>
/// <remarks>
/// <para>Purpose: The one rubble color, shared by the disk that marks a lost city and by the pieces that lie on it.</para>
/// <para>When to use: Wherever rubble is drawn.</para>
/// <para>Expected outcome: The same color on every palette.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapColors
{
    /// <summary>The brown of rubble: <c>#6B4533</c> mixed a quarter of the way toward white, each channel rounded half away from zero, so the heaps and the lost-city disks are a quarter lighter.</summary>
    public static RgbColor Rubble { get; } = RgbColor.FromHex("907466");
}
