using AgentWars.Core.Logging;
using AgentWars.Core.Storage;

namespace AgentWars.Host.Runner;

/// <summary>Finds the folder that holds the match files.</summary>
/// <remarks>
/// <para>Purpose: Gives every match a place for its file when the command line names none.</para>
/// <para>When to use: By <see cref="MatchRunner"/> in local and host modes.</para>
/// <para>Expected outcome: <c>AgentWars/matches</c> under the local application data folder, or the folder that <c>--matches</c> named.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> when the system has no local application data folder.</para>
/// </remarks>
internal static class MatchesFolder
{
    /// <summary>Gets the default folder.</summary>
    /// <remarks>
    /// <para>Purpose: Uses <see cref="Environment.SpecialFolderOption.DoNotVerify"/>, because on Linux the plain call returns an empty text when the folder does not exist.</para>
    /// <para>When to use: When no <c>--matches</c> option was given.</para>
    /// <para>Expected outcome: A path that ends with <c>AgentWars</c> and <c>matches</c>. The folder is not created here.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The system names no such folder. The message advises <c>--matches</c>.</exception>
    public static string Default()
    {
        GameLog.Debug("Finding the default match folder");
        string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        return root.Length == 0
            ? throw new MatchStorageException("This system has no local application data folder for match files. Use --matches <folder> to choose one.")
            : Path.Combine(root, "AgentWars", "matches");
    }

    /// <summary>Gives the folder for a run.</summary>
    /// <remarks>
    /// <para>Purpose: Prefers the folder on the command line.</para>
    /// <para>When to use: By <see cref="MatchRunner"/> before it creates the database.</para>
    /// <para>Expected outcome: The option's folder, or the default.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">No folder was given, and the system has no local application data folder.</exception>
    /// <param name="options">The parsed command line.</param>
    public static string For(RunnerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.MatchesFolder ?? Default();
    }
}
