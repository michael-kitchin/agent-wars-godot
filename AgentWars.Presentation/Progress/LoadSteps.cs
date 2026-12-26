using System.Collections.Immutable;

namespace AgentWars.Presentation.Progress;

/// <summary>The kinds of load that report steps.</summary>
/// <remarks>
/// <para>Purpose: Each kind has its own steps and weights.</para>
/// <para>When to use: Passed to <see cref="LoadSteps.Fraction"/>.</para>
/// <para>Expected outcome: One of the three.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LoadKind
{
    /// <summary>A new match or a joined match's map.</summary>
    Match,

    /// <summary>A saved game.</summary>
    SavedGame,

    /// <summary>A recording of the Electron game.</summary>
    Recording,
}

/// <summary>The weights of the steps of a load, so that one bar moves through all of them.</summary>
/// <remarks>
/// <para>Purpose: A load reports its step as a text. This turns the step into the fraction of the whole load that is done when the step starts, and spreads a step's own amount over its weight.</para>
/// <para>When to use: By the loading screen, each frame.</para>
/// <para>Expected outcome: A fraction that never falls as steps go on and is 1 at <see cref="Done"/>. An unknown step gives null, so the bar flows.</para>
/// <para>Exceptions: None.</para>
/// <para>Basis of the weights: the client's log of a new global map records map data 4.5 s, surface 5.5 s and ground and images 0.9 s, and a start to the first picture of about 15 s, so about 4 s remain for starting the match. A load of Western Europe has the same proportions. A saved game reads and opens a file first, which is short next to the map, and then runs the same map load and match start. A recording reads one file and its first turn. The weights come from one machine and may be corrected after a load is watched.</para>
/// </remarks>
public static class LoadSteps
{
    /// <summary>The step text that ends a load.</summary>
    public const string Done = "Done";

    /// <summary>The step text while a map's data is read.</summary>
    public const string ReadingMapData = "Reading the map data";

    /// <summary>The step text while a map's terrain is built.</summary>
    public const string BuildingTerrain = "Building the terrain";

    /// <summary>The step text while the preview behind the screen turns the loaded terrain into a scene, a part each frame. Only the startup
    /// splash reads it, so no kind of load lists it.</summary>
    public const string DrawingTheMap = "Drawing the map";

    private static readonly ImmutableArray<(string Step, double Weight)> Match =
    [
        (ReadingMapData, 0.30),
        (BuildingTerrain, 0.40),
        ("Starting the match", 0.30),
    ];

    private static readonly ImmutableArray<(string Step, double Weight)> Saved =
    [
        ("Reading the saved game", 0.05),
        ("Opening the saved game", 0.05),
        (ReadingMapData, 0.28),
        (BuildingTerrain, 0.37),
        ("Starting the match", 0.25),
    ];

    private static readonly ImmutableArray<(string Step, double Weight)> Recording =
    [
        ("Reading the recording", 0.50),
        ("Reading the first turn", 0.50),
    ];

    /// <summary>Gets the fraction of the whole load that is done.</summary>
    /// <remarks>
    /// <para>Purpose: The bar's position for a step and an amount within it.</para>
    /// <para>When to use: Each frame by the loading screen.</para>
    /// <para>Expected outcome: The share of the steps before this one plus <paramref name="within"/> of this step's weight, or null when the step is unknown to the kind of load.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">Which load it is.</param>
    /// <param name="step">The step's text.</param>
    /// <param name="within">The fraction of the step that is done, from 0 to 1.</param>
    public static double? Fraction(LoadKind kind, string step, double within = 0.0)
    {
        if (string.Equals(step, Done, StringComparison.Ordinal))
        {
            return 1.0;
        }

        ImmutableArray<(string Step, double Weight)> steps = kind switch
        {
            LoadKind.SavedGame => Saved,
            LoadKind.Recording => Recording,
            _ => Match,
        };
        double before = 0.0;
        foreach ((string name, double weight) in steps)
        {
            if (string.Equals(name, step, StringComparison.Ordinal))
            {
                return before + (weight * (double.IsNaN(within) ? 0.0 : Math.Clamp(within, 0.0, 1.0)));
            }

            before += weight;
        }

        return null;
    }
}
