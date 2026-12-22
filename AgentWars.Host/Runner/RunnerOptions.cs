using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Host.Runner;

/// <summary>The parsed command line of the console program.</summary>
/// <remarks>
/// <para>Purpose: Turns arguments into checked, immutable options, so the rest of the program never sees bad input.</para>
/// <para>When to use: Call <see cref="Parse"/> once at startup.</para>
/// <para>Expected outcome: Options for the chosen mode, with defaults for what was left out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record RunnerOptions
{
    /// <summary>The usage text printed after a bad command line.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a person what the program accepts.</para>
    /// <para>When to use: Logged by <c>Program.cs</c> when <see cref="Parse"/> throws. Update it when an option changes.</para>
    /// <para>Expected outcome: One line of plain text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string UsageText = "Usage: AgentWars.Host local|host [--seats human,ai] [--turns 10] [--seed 1] [--map global] [--data <pack folder>] [--matches <folder>] [--logs <folder>] [--log-level info] [--ai-models scripted] [--ai-efforts default] [--ai-sorts throughput] [--ai-doctrines random] [--consult events] [--ai-messages on] [--agreements limited] [--knocked-out-messages off] [--reveal-direct off] [--ai-only-battles none] [--beat-limit 30] [--battles off] [--turn-timer off] [--player-drops standing-orders] [--pause-on-disconnect any] [--knocked-out-see own] [--human-beat-limit 50] [--sight-cues on] [--full-detail off] (host also takes [--port 47800] [--listen this-computer] [--stand-in-model openai/gpt-4o] [--stand-in-effort default] [--stand-in-sort throughput] [--stand-in-doctrine random]), or AgentWars.Host local|host --load <match file> [--turns 10] [--data <pack folder>] [--matches <folder>] [--logs <folder>] [--log-level info] [--ai-models scripted] [--ai-efforts default] [--ai-sorts throughput] [--consult events] [--ai-seats 2,3] [--human-seats 2] [--full-detail off] (a load cannot take --seats, --map, --seed, --ai-doctrines, --sight-cues or any message, agreement, battle or human option), or AgentWars.Host dedicated --settings <file.json> [--load <match file>] [--data <pack folder>] [--matches <folder>] [--logs <folder>] [--log-level info] (the file holds the port, the map, the seats and the options, and the keys and the password come from AGENT_WARS_OPENROUTER_KEY, AGENT_WARS_STAND_IN_KEY and AGENT_WARS_MATCH_PASSWORD), or AgentWars.Host join --seat 2 [--port 47800] [--address <host name or address>] [--data <pack folder>] [--log-level info] (host and join read a password from the environment variable AGENT_WARS_MATCH_PASSWORD)";

    /// <summary>The environment variable that holds the key of the model service.</summary>
    /// <remarks>
    /// <para>Purpose: The only place the key is read from. There is no option for it, so it never shows in a process list.</para>
    /// <para>When to use: Named in the usage and in the message of a missing key.</para>
    /// <para>Expected outcome: <c>AGENT_WARS_OPENROUTER_KEY</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string KeyVariable = "AGENT_WARS_OPENROUTER_KEY";

    /// <summary>The port used when none is given.</summary>
    /// <remarks>
    /// <para>Purpose: Lets two programs find each other without options.</para>
    /// <para>When to use: When a host or join command line has no <c>--port</c>.</para>
    /// <para>Expected outcome: 47800.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int DefaultPort = 47800;

    /// <summary>The largest port number.</summary>
    /// <remarks>
    /// <para>Purpose: Is the top of the 16-bit port range.</para>
    /// <para>When to use: Used by <see cref="ParsePort"/>.</para>
    /// <para>Expected outcome: 65535.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxPort = 65535;

    /// <summary>The mode.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses whether this process hosts, joins or does everything itself.</para>
    /// <para>When to use: Read by <see cref="MatchRunner.RunAsync"/>.</para>
    /// <para>Expected outcome: One of the three modes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RunnerMode Mode { get; init; }

    /// <summary>The kind of each seat in order.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the seat list.</para>
    /// <para>When to use: In local and host mode. A joiner learns the seats from the host.</para>
    /// <para>Expected outcome: Two to six entries, and none in join mode.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<SeatKind> Seats { get; init; }

    /// <summary>The number of turns to play.</summary>
    /// <remarks>
    /// <para>Purpose: Sets how long the match is.</para>
    /// <para>When to use: In local and host mode. A joiner plays until the host ends the match.</para>
    /// <para>Expected outcome: At least 1, and 10 when not given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Turns { get; init; }

    /// <summary>The random seed.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a match repeatable.</para>
    /// <para>When to use: In local and host mode, for the host's random source.</para>
    /// <para>Expected outcome: Any unsigned 32-bit number, and 1 when not given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required uint Seed { get; init; }

    /// <summary>The port to listen on or connect to.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a joiner find its host.</para>
    /// <para>When to use: In host and join mode. Local mode opens no port.</para>
    /// <para>Expected outcome: 0 to 65535 for host, where 0 picks a free port, and 1 to 65535 for join.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Port { get; init; } = DefaultPort;

    /// <summary>The lowest log level written.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses how much the program says.</para>
    /// <para>When to use: Given to the logger by <c>Program.cs</c> before the match starts.</para>
    /// <para>Expected outcome: One of the logger's four levels, and info when not given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LogLevel LogLevel { get; init; }

    /// <summary>The ID of the map to play.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the host which map to load and play on.</para>
    /// <para>When to use: In local and host modes. A joiner learns the map from its first view.</para>
    /// <para>Expected outcome: A map ID from <see cref="MapCatalog"/>, <c>global</c> when none is given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string MapId { get; init; } = MapCatalog.GlobalId;

    /// <summary>The folder that holds the map packs.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a program load maps from a folder other than the repository's.</para>
    /// <para>When to use: In every mode that loads a map.</para>
    /// <para>Expected outcome: The folder given, or null to use the repository's <c>data/generated</c> folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? DataFolder { get; init; }

    /// <summary>The folder that holds the match files.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a person or a test keep match files somewhere other than the default folder.</para>
    /// <para>When to use: In local and host modes, which write a file for the match. A joiner writes none.</para>
    /// <para>Expected outcome: The folder given, or null to use <see cref="AgentWars.Host.Runner.MatchesFolder.Default"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? MatchesFolder { get; init; }

    /// <summary>The folder that holds the host's log files.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a person or a test keep the log files somewhere other than the default folder.</para>
    /// <para>When to use: In local, host and dedicated modes, which write a log file. A joiner writes none.</para>
    /// <para>Expected outcome: The folder given, or null to use <c>AgentWars/logs</c> under the local application data folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? LogsFolder { get; init; }

    /// <summary>The seat a joiner claims.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a joiner which human seat to ask the host for.</para>
    /// <para>When to use: In join mode only.</para>
    /// <para>Expected outcome: A seat ID in join mode, and null in the other modes. The host may still refuse the claim.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? JoinSeat { get; init; }

    /// <summary>Which models lead the AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: The model options of a <c>local</c> or <c>host</c> match.</para>
    /// <para>When to use: Read when the session is made.</para>
    /// <para>Expected outcome: Every AI seat scripted unless an option names a model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ModelOptions Ai { get; init; } = ModelOptions.Scripted;

    /// <summary>The key of the model service.</summary>
    /// <remarks>
    /// <para>Purpose: Read from the environment variable <see cref="KeyVariable"/> and nowhere else, and only when a model is named. Printing it shows a placeholder.</para>
    /// <para>When to use: Read when the client is made.</para>
    /// <para>Expected outcome: Null when every commander is scripted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ApiKey? AiKey { get; init; }

    /// <summary>The options of the stand-in commander, which only the host mode takes.</summary>
    /// <remarks>
    /// <para>Purpose: Names the model that plays a seat for a player who dropped.</para>
    /// <para>When to use: By the session's set-up in the host mode.</para>
    /// <para>Expected outcome: <see cref="StandInOptions.None"/> when no stand-in model is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StandInOptions StandIn { get; init; } = StandInOptions.None;

    /// <summary>The stand-in's own key, read from <see cref="StandInOptions.KeyVariable"/>, or null when no stand-in model is named.</summary>
    public ApiKey? StandInKey { get; init; }

    /// <summary>The options for messages and agreements that the match starts with.</summary>
    /// <remarks>
    /// <para>Purpose: Names the four options that the console sets, and the two that the host seat can change later.</para>
    /// <para>When to use: When the match is made, in the local and host modes.</para>
    /// <para>Expected outcome: The default settings when the command line names none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DiplomacySettings Diplomacy { get; init; } = DiplomacySettings.Default;

    /// <summary>The options for tactical battles.</summary>
    /// <remarks>
    /// <para>Purpose: Applied to the match's state when the session is made.</para>
    /// <para>When to use: Read by <see cref="MatchRunner"/>.</para>
    /// <para>Expected outcome: Battles off unless an option says otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleSettings Battles { get; init; } = BattleSettings.Off;

    /// <summary>The options for matches with several people.</summary>
    /// <remarks>
    /// <para>Purpose: <c>--turn-timer</c>, <c>--player-drops</c>, <c>--pause-on-disconnect</c> and <c>--knocked-out-see</c>, applied to the match's state when the session is made. <c>--human-beat-limit</c> goes into <see cref="Battles"/>.</para>
    /// <para>When to use: Read by <see cref="MatchRunner"/>.</para>
    /// <para>Expected outcome: <see cref="HumanSettings.Default"/> unless an option says otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HumanSettings Humans { get; init; } = HumanSettings.Default;

    /// <summary>What the command line says about loading a saved match, or null for a new match.</summary>
    /// <remarks>
    /// <para>Purpose: A load takes its seats, map, seed and rules from the file, so those options are unused and the model options wait until the file's seats are known.</para>
    /// <para>When to use: Read by the local and host modes.</para>
    /// <para>Expected outcome: Null without <c>--load</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LoadOptions? Load { get; init; }

    /// <summary>Whether the match file keeps every prompt, reply and random draw.</summary>
    /// <remarks>
    /// <para>Purpose: <c>--full-detail on|off</c>, allowed with and without <c>--load</c>.</para>
    /// <para>When to use: Read when the session is made.</para>
    /// <para>Expected outcome: False by default. It counts for one run and is not stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool FullDetail { get; init; }

    /// <summary>Whether the lines of what the AI commanders could see are worked out.</summary>
    /// <remarks>
    /// <para>Purpose: <c>--sight-cues on|off</c>. It is refused with <c>join</c> and with <c>--load</c>, because a loaded match keeps its own.</para>
    /// <para>When to use: Read when the match is made.</para>
    /// <para>Expected outcome: True by default. The lines are only worked out while fog of war is on, which the console's matches have off, so this changes the match file's option and nothing else there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool SightCues { get; init; } = true;

    /// <summary>Where a host listens, which host a joiner connects to, and the password.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the options for playing between computers.</para>
    /// <para>When to use: By the host and join modes.</para>
    /// <para>Expected outcome: This computer only, with no password, unless the options say otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public NetworkOptions Network { get; init; } = NetworkOptions.None;

    /// <summary>The settings of a dedicated host, or null in every other mode.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the checked settings file to the dedicated host.</para>
    /// <para>When to use: Read in <see cref="RunnerMode.Dedicated"/> only.</para>
    /// <para>Expected outcome: Set by the dedicated mode's parser.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DedicatedOptions? Dedicated { get; init; }

    /// <summary>Reads an environment variable.</summary>
    /// <remarks>
    /// <para>Purpose: A load reads the key only once it knows that a model would lead a seat, so it keeps the reader that the command line was parsed with.</para>
    /// <para>When to use: By the load.</para>
    /// <para>Expected outcome: The process environment, or the reader that a test gave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal Func<string, string?> EnvironmentReader { get; init; } = Environment.GetEnvironmentVariable;

    /// <summary>Points the model client at another address.</summary>
    /// <remarks>
    /// <para>Purpose: Lets tests play a model that a server on this machine answers. There is no option for it.</para>
    /// <para>When to use: Only in tests.</para>
    /// <para>Expected outcome: Null, which means the real service.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal Uri? ModelServiceAddress { get; init; }

    /// <summary>Parses command-line arguments.</summary>
    /// <remarks>
    /// <para>Purpose: The mode comes first and is required. Unknown options, a repeated option, a missing value, and an option the mode does not use are errors. Numbers use the invariant culture, and only the exact lower-case names are accepted for seats and levels.</para>
    /// <para>When to use: At startup, with the program's arguments.</para>
    /// <para>Expected outcome: The options.</para>
    /// </remarks>
    /// <param name="args">The program's arguments.</param>
    /// <exception cref="ArgumentNullException">The argument list is null.</exception>
    /// <exception cref="FormatException">The arguments are not valid, with a one-line reason.</exception>
    public static RunnerOptions Parse(IReadOnlyList<string> args) => Parse(args, Environment.GetEnvironmentVariable);

    /// <summary>Parses a command line with an injected reader of environment variables.</summary>
    /// <remarks>
    /// <para>Purpose: Lets tests give or withhold the key without setting a variable.</para>
    /// <para>When to use: In tests. The program calls the shorter overload.</para>
    /// <para>Expected outcome: The options. The key is read only when a model is named.</para>
    /// <para>Exceptions: A format exception for a bad line, or for a named model with no usable key. The message names the variable and never its value.</para>
    /// </remarks>
    /// <param name="args">The command line.</param>
    /// <param name="environment">Reads an environment variable, or returns null.</param>
    public static RunnerOptions Parse(IReadOnlyList<string> args, Func<string, string?> environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(args);
        GameLog.Debug("Parsing {0} arguments", args.Count);
        if (args.Count > 0 && string.Equals(args[0], "dedicated", StringComparison.Ordinal))
        {
            return DedicatedOptions.Parse(args, environment);
        }

        RunnerMode mode = args.Count == 0 ? throw new FormatException("The first argument must be a mode: local, host, join or dedicated.") : args[0] switch
        {
            "local" => RunnerMode.Local,
            "host" => RunnerMode.Host,
            "join" => RunnerMode.Join,
            _ => throw new FormatException("The first argument must be a mode: local, host, join or dedicated."),
        };
        Dictionary<string, string> values = ReadOptions(args, mode);
        LoadOptions? load = mode == RunnerMode.Join ? null : LoadOptions.Parse(values);
        ImmutableArray<SeatKind> seatKinds = values.TryGetValue("--seats", out string? seatText) ? ParseSeats(seatText) : mode == RunnerMode.Join || load is not null ? [] : [SeatKind.Human, SeatKind.Ai];
        ModelOptions ai = mode == RunnerMode.Join || load is not null ? ModelOptions.Scripted : ModelOptions.Parse(values, seatKinds.Count(kind => kind == SeatKind.Ai));
        bool keepsDefaults = mode == RunnerMode.Join || load is not null;
        StandInOptions standIn = mode == RunnerMode.Host ? StandInOptions.Parse(values) : StandInOptions.None;
        return new RunnerOptions
        {
            Ai = ai,
            Diplomacy = mode == RunnerMode.Join || load is not null ? DiplomacySettings.Default : DiplomacyOptions.Parse(values),
            Battles = mode == RunnerMode.Join || load is not null ? BattleSettings.Off : BattleOptions.Parse(values) with { HumanBeatLimit = keepsDefaults ? HumanBeatLimits.DefaultLimit : HumanOptions.ParseBeatLimit(values) },
            Humans = keepsDefaults ? HumanSettings.Default : HumanOptions.Parse(values),
            Load = load,
            FullDetail = SwitchOption.Parse(values, "--full-detail", false),
            SightCues = SwitchOption.Parse(values, "--sight-cues", true),
            Network = NetworkOptions.Parse(values, mode, values.TryGetValue("--port", out string? networkPort) ? ParsePort(networkPort, mode == RunnerMode.Join ? 1 : 0) : DefaultPort, environment),
            EnvironmentReader = environment,
            AiKey = ai.UsesModel ? ReadKey(environment) : null,
            StandIn = standIn,
            StandInKey = standIn.UsesModel ? StandInOptions.ReadKey(environment) : null,
            Mode = mode,
            Seats = seatKinds,
            Turns = values.TryGetValue("--turns", out string? turns) ? ParseTurns(turns) : 10,
            Seed = values.TryGetValue("--seed", out string? seed) ? ParseSeed(seed) : 1,
            Port = values.TryGetValue("--port", out string? port) ? ParsePort(port, mode == RunnerMode.Join ? 1 : 0) : DefaultPort,
            LogLevel = values.TryGetValue("--log-level", out string? level) ? ParseLevel(level) : LogLevel.Info,
            JoinSeat = mode == RunnerMode.Join ? ParseJoinSeat(values) : null,
            MapId = values.TryGetValue("--map", out string? map) ? ParseMap(map) : MapCatalog.GlobalId,
            DataFolder = values.GetValueOrDefault("--data"),
            MatchesFolder = values.GetValueOrDefault("--matches"),
            LogsFolder = values.GetValueOrDefault("--logs"),
        };
    }

    /// <summary>Reads the option names and values and checks each name.</summary>
    /// <remarks>
    /// <para>Purpose: Rejects unknown options, repeats, missing values and options the mode does not use.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The raw text of each option given, by name.</para>
    /// </remarks>
    /// <param name="args">The program's arguments, with the mode first.</param>
    /// <param name="mode">The mode, which decides which options are allowed.</param>
    /// <exception cref="FormatException">An option is unknown, repeated, missing its value, or not used in this mode.</exception>
    private static Dictionary<string, string> ReadOptions(IReadOnlyList<string> args, RunnerMode mode)
    {
        string[] allowed = mode switch
        {
            RunnerMode.Local => ["--seats", "--turns", "--seed", "--map", "--data", "--matches", "--logs", "--log-level", "--full-detail", "--sight-cues", .. ModelOptions.OptionNames, .. DiplomacyOptions.OptionNames, .. BattleOptions.OptionNames, .. HumanOptions.OptionNames, .. LoadOptions.OptionNames],
            RunnerMode.Host => ["--seats", "--turns", "--seed", "--map", "--data", "--matches", "--logs", "--port", "--log-level", "--full-detail", "--sight-cues", .. ModelOptions.OptionNames, .. StandInOptions.OptionNames, .. DiplomacyOptions.OptionNames, .. BattleOptions.OptionNames, .. HumanOptions.OptionNames, .. LoadOptions.OptionNames, .. NetworkOptions.OptionNames],
            _ => ["--seat", "--port", "--data", "--log-level", .. NetworkOptions.OptionNames],
        };
        Dictionary<string, string> values = new(StringComparer.Ordinal);
        for (int index = 1; index < args.Count; index += 2)
        {
            string name = args[index];
            if (!allowed.Contains(name, StringComparer.Ordinal))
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

        return values;
    }

    /// <summary>Reads the key of the model service.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a missing or unusable key into a one-line reason that names the variable and never its value.</para>
    /// <para>When to use: Only when an option names a model.</para>
    /// <para>Expected outcome: The key, which prints as a placeholder.</para>
    /// </remarks>
    /// <param name="environment">Reads an environment variable, or returns null.</param>
    /// <exception cref="FormatException">The variable is missing, blank or holds no usable key.</exception>
    private static ApiKey ReadKey(Func<string, string?> environment) =>
        TryReadKey(environment, out string? problem)
            ?? throw new FormatException(problem == NoKey
                ? $"A model is named, so the environment variable {KeyVariable} must hold an OpenRouter key."
                : $"The environment variable {KeyVariable} does not hold a usable key.");

    /// <summary>The problem text of a key variable that holds nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the log line of a load say why a stored model plays scripted.</para>
    /// <para>When to use: Compared with the problem that <see cref="TryReadKey"/> gives.</para>
    /// <para>Expected outcome: A frozen text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal const string NoKey = "holds no key";

    /// <summary>Reads the key from the environment without throwing.</summary>
    /// <remarks>
    /// <para>Purpose: A load needs a key only for a seat that a stored model leads, and a missing key is then only a log line.</para>
    /// <para>When to use: By <see cref="ReadKey"/> and by the load.</para>
    /// <para>Expected outcome: The key, or null with a problem that is <see cref="NoKey"/> or "holds no usable key". Nothing about the key's text leaves this method.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="environment">The environment reader.</param>
    /// <param name="problem">Why there is no key.</param>
    internal static ApiKey? TryReadKey(Func<string, string?> environment, out string? problem)
    {
        string? text = environment(KeyVariable);
        problem = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            problem = NoKey;
            return null;
        }

        try
        {
            return new ApiKey(text);
        }
        catch (ArgumentException)
        {
            // The caught exception is neither logged nor passed on, so nothing about the key's text can leave this method.
            problem = "holds no usable key";
            return null;
        }
    }

    /// <summary>Parses a comma-separated list of human and ai.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts only those exact names, because Enum.Parse also accepts numbers.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The seat kinds in order.</para>
    /// </remarks>
    /// <param name="text">The option value.</param>
    /// <exception cref="FormatException">A name is not human or ai, or the seat count is not supported.</exception>
    private static ImmutableArray<SeatKind> ParseSeats(string text)
    {
        ImmutableArray<SeatKind> kinds = [.. text.Split(',').Select(name => name switch
        {
            "human" => SeatKind.Human,
            "ai" => SeatKind.Ai,
            _ => throw new FormatException("A seat must be human or ai."),
        })];
        if (kinds.Length is < SeatList.MinSeats or > SeatList.MaxSeats)
        {
            throw new FormatException($"A match needs {SeatList.MinSeats} to {SeatList.MaxSeats} seats.");
        }

        return kinds;
    }

    /// <summary>Parses a port.</summary>
    /// <remarks>
    /// <para>Purpose: Requires a plain number from the minimum to 65535.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The port.</para>
    /// </remarks>
    /// <param name="text">The option value.</param>
    /// <param name="minimum">0 for a host, which may ask for a free port, and 1 for a joiner.</param>
    /// <exception cref="FormatException">The text is not a whole number in the range.</exception>
    private static int ParsePort(string text, int minimum) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int port) && port >= minimum && port <= MaxPort
            ? port
            : throw new FormatException($"--port must be a whole number from {minimum} to {MaxPort}.");

    /// <summary>Reads the joiner's seat.</summary>
    /// <remarks>
    /// <para>Purpose: The seat is required in join mode, given as a number.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The seat ID.</para>
    /// </remarks>
    /// <param name="values">The option values.</param>
    /// <exception cref="FormatException">The option is missing or is not a number from 1 to <see cref="SeatList.MaxSeats"/>.</exception>
    private static SeatId ParseJoinSeat(Dictionary<string, string> values) =>
        values.TryGetValue("--seat", out string? text)
            ? SeatId.TryParse("seat" + text) ?? throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"--seat must be a number from 1 to {SeatList.MaxSeats}."))
            : throw new FormatException("The join mode needs --seat.");

    /// <summary>Parses the map ID.</summary>
    /// <remarks>
    /// <para>Purpose: Requires an ID that the catalog knows, before any pack is read.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The ID.</para>
    /// </remarks>
    /// <param name="text">The option value.</param>
    /// <exception cref="FormatException">The map is not in the catalog.</exception>
    private static string ParseMap(string text) =>
        MapCatalog.Exists(text) ? text : throw new FormatException($"--map must be one of: {string.Join(", ", MapCatalog.Ids)}.");

    /// <summary>Parses the turn count.</summary>
    /// <remarks>
    /// <para>Purpose: Requires a plain number of at least 1.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The turn count.</para>
    /// </remarks>
    /// <param name="text">The option value.</param>
    /// <exception cref="FormatException">The text is not a whole number of at least 1.</exception>
    private static int ParseTurns(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int turns) && turns >= 1
            ? turns
            : throw new FormatException("--turns must be a whole number of at least 1.");

    /// <summary>Parses the seed.</summary>
    /// <remarks>
    /// <para>Purpose: Requires a plain unsigned 32-bit number.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The seed.</para>
    /// </remarks>
    /// <param name="text">The option value.</param>
    /// <exception cref="FormatException">The text is not a whole number from 0 to 4294967295.</exception>
    private static uint ParseSeed(string text) =>
        uint.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out uint seed)
            ? seed
            : throw new FormatException("--seed must be a whole number from 0 to 4294967295.");

    /// <summary>Parses a log level name.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts only the logger's four lower-case names.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The level.</para>
    /// </remarks>
    /// <param name="text">The option value.</param>
    /// <exception cref="FormatException">The text is not one of the four names.</exception>
    internal static LogLevel ParseLevel(string text) => text switch
    {
        "trace" => LogLevel.Trace,
        "debug" => LogLevel.Debug,
        "info" => LogLevel.Info,
        "error" => LogLevel.Error,
        _ => throw new FormatException("--log-level must be trace, debug, info or error."),
    };
}
