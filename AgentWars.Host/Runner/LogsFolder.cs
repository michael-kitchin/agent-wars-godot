namespace AgentWars.Host.Runner;

/// <summary>Finds the folder of the host program's log files.</summary>
/// <remarks>
/// <para>Purpose: One place says where the host's log goes when the operator names no folder, in the style of <see cref="MatchesFolder"/>.</para>
/// <para>When to use: At the start of <c>local</c>, <c>host</c> and <c>dedicated</c>.</para>
/// <para>Expected outcome: <c>AgentWars/logs</c> under the local application data folder, or the folder of <c>--logs</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LogsFolder
{
    /// <summary>Gives the default folder.</summary>
    /// <remarks>
    /// <para>Purpose: Where a person finds the log without being told.</para>
    /// <para>When to use: When no folder was named.</para>
    /// <para>Expected outcome: The folder's path, or null when this system has no local application data folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string? Default()
    {
        string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        return root.Length == 0 ? null : Path.Combine(root, "AgentWars", "logs");
    }

    /// <summary>Gives the folder for a run.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the option.</para>
    /// <para>When to use: At the start of a run.</para>
    /// <para>Expected outcome: The option's folder, or the default, which may be null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The options.</param>
    public static string? For(RunnerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.LogsFolder ?? Default();
    }
}
