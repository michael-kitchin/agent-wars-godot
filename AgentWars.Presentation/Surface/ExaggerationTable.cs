namespace AgentWars.Presentation.Surface;

/// <summary>The numbers behind the relief settings.</summary>
/// <remarks>
/// <para>Purpose: A map with bigger hexes needs more exaggeration to show the same relief, and a battle needs less. Off is 1 and High is twice Default. These Default numbers are proposals that wait for the user's acceptance.</para>
/// <para>When to use: When a surface or a test needs the factor for a setting.</para>
/// <para>Expected outcome: A positive factor.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ExaggerationTable
{
    /// <summary>Strategic Default for strategic resolutions 1, 2 and 3.</summary>
    /// <remarks>
    /// <para>Purpose: 30, 15 and 10.</para>
    /// <para>When to use: By <see cref="DefaultFor"/>.</para>
    /// <para>Expected outcome: Three numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly double[] StrategicDefaults = [30.0, 15.0, 10.0];

    /// <summary>Battle Default for strategic resolutions 1, 2 and 3.</summary>
    /// <remarks>
    /// <para>Purpose: 3.5, 2 and 1.5.</para>
    /// <para>When to use: By <see cref="DefaultFor"/>.</para>
    /// <para>Expected outcome: Three numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly double[] BattleDefaults = [3.5, 2.0, 1.5];

    /// <summary>Gives the Default number for a map.</summary>
    /// <remarks>
    /// <para>Purpose: Looks the number up by the map's strategic resolution.</para>
    /// <para>When to use: By <see cref="Factor"/> and by the panel.</para>
    /// <para>Expected outcome: The number from the table.</para>
    /// </remarks>
    /// <param name="strategicResolution">The map's strategic resolution, 1 to 3.</param>
    /// <param name="battle">Whether the surface is a battle.</param>
    /// <exception cref="ArgumentOutOfRangeException">The resolution is not 1 to 3.</exception>
    public static double DefaultFor(int strategicResolution, bool battle)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(strategicResolution, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(strategicResolution, StrategicDefaults.Length);
        return (battle ? BattleDefaults : StrategicDefaults)[strategicResolution - 1];
    }

    /// <summary>Gives the factor for a setting.</summary>
    /// <remarks>
    /// <para>Purpose: Off is 1, Default is the table's number and High is twice Default.</para>
    /// <para>When to use: When building a drawn ground or a mesh.</para>
    /// <para>Expected outcome: A positive factor.</para>
    /// </remarks>
    /// <param name="setting">The setting.</param>
    /// <param name="strategicResolution">The map's strategic resolution, 1 to 3.</param>
    /// <param name="battle">Whether the surface is a battle.</param>
    /// <exception cref="ArgumentOutOfRangeException">The setting or the resolution is unknown.</exception>
    public static double Factor(ReliefExaggeration setting, int strategicResolution, bool battle) => setting switch
    {
        ReliefExaggeration.Off => 1.0,
        ReliefExaggeration.Default => DefaultFor(strategicResolution, battle),
        ReliefExaggeration.High => 2.0 * DefaultFor(strategicResolution, battle),
        _ => throw new ArgumentOutOfRangeException(nameof(setting)),
    };
}
