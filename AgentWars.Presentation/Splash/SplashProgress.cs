using AgentWars.Presentation.Progress;

namespace AgentWars.Presentation.Splash;

/// <summary>Turns the startup work into the fraction that the splash bar shows.</summary>
/// <remarks>
/// <para>Purpose: The work reports only its steps, so the bar moves by the weight of the step and by how long the step has run.</para>
/// <para>When to use: By the startup splash, each frame.</para>
/// <para>Expected outcome: A fraction from 0 to 1 that keeps rising while a stage runs, ever more slowly, and never reaches the next stage's start.</para>
/// <para>Exceptions: None.</para>
/// <para>Basis of the numbers: on the development machine the global map's preview load takes about 12 s, of which the map data takes 4.5 s, the surface 5.3 s, the ground and images 0.8 s and drawing the scene 1 s. The read of the installed maps is about 1 s.</para>
/// </remarks>
public static class SplashProgress
{
    /// <summary>The share of the bar for reading the installed maps.</summary>
    public const double ReadingMapsWeight = 0.08;

    /// <summary>The share of the bar for reading the map data.</summary>
    public const double ReadingMapDataWeight = 0.37;

    /// <summary>The share of the bar for building the terrain.</summary>
    public const double BuildingTerrainWeight = 0.47;

    /// <summary>The share of the bar for drawing the scene.</summary>
    public const double DrawingTheMapWeight = 0.08;

    /// <summary>The expected milliseconds of reading the installed maps.</summary>
    public const long ReadingMapsMilliseconds = 1000;

    /// <summary>The expected milliseconds of reading the map data.</summary>
    public const long ReadingMapDataMilliseconds = 4500;

    /// <summary>The expected milliseconds of building the terrain.</summary>
    public const long BuildingTerrainMilliseconds = 6100;

    /// <summary>The expected milliseconds of drawing the scene.</summary>
    public const long DrawingTheMapMilliseconds = 1000;

    /// <summary>The most of a stage that time alone may fill, so a slow stage never looks finished.</summary>
    public const double MostOfStage = 0.9;

    /// <summary>Gets the fraction of the startup work that is shown.</summary>
    /// <remarks>
    /// <para>Purpose: The bar's position for a stage and the time spent in it.</para>
    /// <para>When to use: Each frame by the splash.</para>
    /// <para>Expected outcome: The earlier stages' weights plus this stage's weight times <see cref="MostOfStage"/> times 1 − e^(−time ÷ expected
    /// time), so the bar never stops, even in a stage that runs long. 1 at <see cref="SplashStage.Done"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stage">The stage.</param>
    /// <param name="millisecondsInStage">The milliseconds since the stage began. A negative value counts as 0.</param>
    /// <returns>The fraction from 0 to 1.</returns>
    public static double Fraction(SplashStage stage, long millisecondsInStage)
    {
        (double before, double weight, long expected) = stage switch
        {
            SplashStage.ReadingMaps => (0.0, ReadingMapsWeight, ReadingMapsMilliseconds),
            SplashStage.ReadingMapData => (ReadingMapsWeight, ReadingMapDataWeight, ReadingMapDataMilliseconds),
            SplashStage.BuildingTerrain => (ReadingMapsWeight + ReadingMapDataWeight, BuildingTerrainWeight, BuildingTerrainMilliseconds),
            SplashStage.DrawingTheMap => (ReadingMapsWeight + ReadingMapDataWeight + BuildingTerrainWeight, DrawingTheMapWeight, DrawingTheMapMilliseconds),
            _ => (1.0, 0.0, 1L),
        };
        double share = MostOfStage * (1.0 - Math.Exp(-Math.Max(0L, millisecondsInStage) / (double)expected));
        return before + (weight * share);
    }

    /// <summary>Gets the stage from what the client knows.</summary>
    /// <remarks>
    /// <para>Purpose: The maps are read first, then the backdrop map loads in two steps and is drawn.</para>
    /// <para>When to use: Each frame by the splash.</para>
    /// <para>Expected outcome: A stage. A backdrop that is settled, drawn or not, ends the work.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapsRead">Whether the read of the installed maps has finished.</param>
    /// <param name="backdropSettled">Whether the backdrop is drawn, has failed or has no map.</param>
    /// <param name="mapStep">The step of the backdrop's load, or null before the load reports one.</param>
    /// <returns>The stage.</returns>
    public static SplashStage StageOf(bool mapsRead, bool backdropSettled, string? mapStep)
    {
        if (!mapsRead)
        {
            return SplashStage.ReadingMaps;
        }

        if (backdropSettled)
        {
            return SplashStage.Done;
        }

        if (string.Equals(mapStep, LoadSteps.DrawingTheMap, StringComparison.Ordinal))
        {
            return SplashStage.DrawingTheMap;
        }

        return string.Equals(mapStep, LoadSteps.BuildingTerrain, StringComparison.Ordinal) ? SplashStage.BuildingTerrain : SplashStage.ReadingMapData;
    }
}
