using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Runner;

/// <summary>The command line of the dedicated mode, with the settings file read.</summary>
/// <remarks>
/// <para>Purpose: <c>dedicated --settings &lt;file&gt; [--load &lt;match file&gt;] [--data &lt;folder&gt;] [--matches &lt;folder&gt;] [--logs &lt;folder&gt;] [--log-level info]</c> runs a match with no window and no player. The file holds everything else, and the secrets come from environment variables.</para>
/// <para>When to use: Made by <see cref="RunnerOptions.Parse(IReadOnlyList{string})"/> when the first argument is <c>dedicated</c>.</para>
/// <para>Expected outcome: Settings that were checked before anything is opened.</para>
/// <para>Exceptions: None. The parsers throw <see cref="FormatException"/>.</para>
/// </remarks>
/// <param name="SettingsFile">The settings file.</param>
/// <param name="Settings">What the file holds, checked.</param>
/// <param name="Password">The match password from the environment, or null.</param>
public sealed record DedicatedOptions(string SettingsFile, DedicatedSettings Settings, string? Password)
{
    /// <summary>The options that the mode takes.</summary>
    private static readonly string[] Allowed = ["--settings", "--load", "--data", "--matches", "--logs", "--log-level"];

    /// <summary>Reads the arguments after the mode, and the settings file they name.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the general options of a run from them, so the mode shares the data folder, the matches folder and the log level with the others.</para>
    /// <para>When to use: At startup.</para>
    /// <para>Expected outcome: Options whose mode is <see cref="RunnerMode.Dedicated"/>.</para>
    /// <para>Exceptions: <see cref="FormatException"/> for a bad argument or a bad file.</para>
    /// </remarks>
    /// <param name="args">The whole command line, mode first.</param>
    /// <param name="environment">Reads an environment variable.</param>
    internal static RunnerOptions Parse(IReadOnlyList<string> args, Func<string, string?> environment)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(environment);
        Dictionary<string, string> values = new(StringComparer.Ordinal);
        for (int index = 1; index < args.Count; index += 2)
        {
            string name = args[index];
            if (!Allowed.Contains(name, StringComparer.Ordinal))
            {
                throw new FormatException($"The option {name} is unknown or not used in this mode.");
            }

            if (index + 1 >= args.Count)
            {
                throw new FormatException($"The option {name} needs a value.");
            }

            if (!values.TryAdd(name, args[index + 1]))
            {
                throw new FormatException($"The option {name} was given more than once.");
            }
        }

        string file = values.GetValueOrDefault("--settings") ?? throw new FormatException("The dedicated mode needs --settings <file>.");
        LoadOptions? load = values.TryGetValue("--load", out string? loadFile) ? new LoadOptions(loadFile, [], [], ImmutableDictionary<string, string>.Empty) : null;
        DedicatedSettings settings = DedicatedSettings.Read(file, load is not null, environment);
        string? password = environment(NetworkOptions.PasswordVariable);
        if (!string.IsNullOrEmpty(password) && !AgentWars.Host.Connections.PasswordKey.IsUsable(password))
        {
            throw new FormatException($"The environment variable {NetworkOptions.PasswordVariable} must hold 1 to 64 characters.");
        }

        GameLog.Debug("Read the settings of a dedicated host with {0} seats", settings.Seats.Length);
        return new RunnerOptions
        {
            Mode = RunnerMode.Dedicated,
            Seats = [.. settings.Seats.Select(seat => seat.Kind)],
            Turns = settings.Turns,
            Seed = settings.Seed,
            Port = settings.Port,
            MapId = settings.MapId,
            LogLevel = values.TryGetValue("--log-level", out string? level) ? RunnerOptions.ParseLevel(level) : LogLevel.Info,
            DataFolder = values.GetValueOrDefault("--data"),
            MatchesFolder = values.GetValueOrDefault("--matches"),
            LogsFolder = values.GetValueOrDefault("--logs"),
            Load = load,
            Diplomacy = settings.Diplomacy,
            Battles = settings.Battles,
            Humans = settings.Humans,
            SightCues = settings.SightCues,
            FullDetail = settings.FullDetail,
            StandIn = settings.StandIn,
            StandInKey = settings.StandIn.UsesModel ? StandInOptions.ReadKey(environment) : null,
            Network = new NetworkOptions(settings.Listen, null, string.IsNullOrEmpty(password) ? null : password),
            EnvironmentReader = environment,
            Dedicated = new DedicatedOptions(file, settings, string.IsNullOrEmpty(password) ? null : password),
        };
    }
}
