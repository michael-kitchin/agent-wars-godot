namespace AgentWars.Presentation.Map;

/// <summary>The rules of the <c>buildtime=</c> launch option.</summary>
/// <remarks>
/// <para>Purpose: <c>buildtime=&lt;file&gt;</c> times a build edit of many hexes in a saved match, so it needs <c>load=</c> and goes with none of the options that open or drive another screen.</para>
/// <para>When to use: <see cref="MapLaunchOptions.Parse"/> calls <see cref="Check"/> after the other checks.</para>
/// <para>Expected outcome: A refused option leaves <see cref="MapLaunchOptions.BuildTime"/> null and adds one problem sentence. <c>screenshot=</c> goes with it and saves the Build tab's footer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BuildTimeLaunch
{
    private static readonly string[] Clashing = ["match", "map", "select", "battle", "busy", "weather", "measure", "recording", "join", "host", "panel", "docshot"];

    /// <summary>Checks the option against the others.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: Once, at the end of parsing.</para>
    /// <para>Expected outcome: The options unchanged when the option fits or was not given. Otherwise <see cref="MapLaunchOptions.BuildTime"/> is cleared and one sentence says why. The sentence never holds a path.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when an argument is null.</para>
    /// </remarks>
    /// <param name="options">The options after parsing.</param>
    /// <param name="given">The lowercase names of the options that were given.</param>
    public static (MapLaunchOptions Options, string? Problem) Check(MapLaunchOptions options, IReadOnlySet<string> given)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(given);
        if (options.BuildTime is null)
        {
            return (options, null);
        }

        // join= and host= are read before the other options, so they are not among the given names.
        string? clash = Clashing.Where(given.Contains).FirstOrDefault()
            ?? (options.Network.Join is not null ? "join" : options.Network.Host ? "host" : null);
        string? refusal = clash is not null ? $"It cannot be used with {clash}=." : options.Load is null ? "It needs load=<file>." : null;
        return refusal is null ? (options, null) : (options with { BuildTime = null }, $"Bad option 'buildtime'. {refusal} It is ignored.");
    }
}
