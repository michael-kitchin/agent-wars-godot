using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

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
    /// <para>When to use: Printed by the program.</para>
    /// <para>Expected outcome: One line of plain text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string UsageText = "Usage: AgentWars.Host local|host [--seats human,ai] [--turns 10] [--seed 1] [--log-level info] (host also takes [--port 47800]), or AgentWars.Host join --seat 2 [--port 47800] [--log-level info]";

    /// <summary>The port used when none is given.</summary>
    /// <remarks>
    /// <para>Purpose: Lets two programs find each other without options.</para>
    /// <para>When to use: Used by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: 47800.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int DefaultPort = 47800;

    /// <summary>The largest port number.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds the port option.</para>
    /// <para>When to use: Used by <see cref="ParsePort"/>.</para>
    /// <para>Expected outcome: 65535.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxPort = 65535;

    /// <summary>The mode.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses what the program does.</para>
    /// <para>When to use: Read by the runner.</para>
    /// <para>Expected outcome: Always set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RunnerMode Mode { get; init; }

    /// <summary>The kind of each seat in order.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the seat list.</para>
    /// <para>When to use: Read by the runner.</para>
    /// <para>Expected outcome: Two to four entries, and none in join mode.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<SeatKind> Seats { get; init; }

    /// <summary>The number of turns to play.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the match.</para>
    /// <para>When to use: Read by the runner.</para>
    /// <para>Expected outcome: At least 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Turns { get; init; }

    /// <summary>The random seed.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a match repeatable.</para>
    /// <para>When to use: Read by the runner.</para>
    /// <para>Expected outcome: Any unsigned 32-bit number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required uint Seed { get; init; }

    /// <summary>The port to listen on or connect to.</summary>
    /// <remarks>
    /// <para>Purpose: Joins a hosted match.</para>
    /// <para>When to use: Read by the runner.</para>
    /// <para>Expected outcome: 0 to 65535 for host, where 0 picks a free port, and 1 to 65535 for join.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Port { get; init; } = DefaultPort;

    /// <summary>The lowest log level written.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses how much the program says.</para>
    /// <para>When to use: Read by the program.</para>
    /// <para>Expected outcome: One of the logger's four levels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LogLevel LogLevel { get; init; }

    /// <summary>The seat a joiner claims.</summary>
    /// <remarks>
    /// <para>Purpose: Names the seat in join mode.</para>
    /// <para>When to use: Read by the runner.</para>
    /// <para>Expected outcome: Null in the other modes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? JoinSeat { get; init; }

    /// <summary>Parses command-line arguments.</summary>
    /// <remarks>
    /// <para>Purpose: The mode comes first and is required. Unknown options, a repeated option, a missing value, and an option the mode does not use are errors. Numbers use the invariant culture, and only the exact lower-case names are accepted for seats and levels.</para>
    /// <para>When to use: At startup, with the program's arguments.</para>
    /// <para>Expected outcome: The options.</para>
    /// </remarks>
    /// <param name="args">The program's arguments.</param>
    /// <exception cref="FormatException">The arguments are not valid, with a one-line reason.</exception>
    public static RunnerOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        GameLog.Debug("Parsing {0} arguments", args.Count);
        RunnerMode mode = args.Count == 0 ? throw new FormatException("The first argument must be a mode: local, host or join.") : args[0] switch
        {
            "local" => RunnerMode.Local,
            "host" => RunnerMode.Host,
            "join" => RunnerMode.Join,
            _ => throw new FormatException("The first argument must be a mode: local, host or join."),
        };
        Dictionary<string, string> values = ReadOptions(args, mode);
        return new RunnerOptions
        {
            Mode = mode,
            Seats = values.TryGetValue("--seats", out string? seats) ? ParseSeats(seats) : mode == RunnerMode.Join ? [] : [SeatKind.Human, SeatKind.Ai],
            Turns = values.TryGetValue("--turns", out string? turns) ? ParseTurns(turns) : 10,
            Seed = values.TryGetValue("--seed", out string? seed) ? ParseSeed(seed) : 1,
            Port = values.TryGetValue("--port", out string? port) ? ParsePort(port, mode == RunnerMode.Join ? 1 : 0) : DefaultPort,
            LogLevel = values.TryGetValue("--log-level", out string? level) ? ParseLevel(level) : LogLevel.Info,
            JoinSeat = mode == RunnerMode.Join ? ParseJoinSeat(values) : null,
        };
    }

    /// <summary>Reads the option names and values and checks each name.</summary>
    /// <remarks>
    /// <para>Purpose: Rejects unknown options, repeats, missing values and options the mode does not use.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: A dictionary of option names to values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="args">The program's arguments, with the mode first.</param>
    /// <param name="mode">The mode, which decides which options are allowed.</param>
    private static Dictionary<string, string> ReadOptions(IReadOnlyList<string> args, RunnerMode mode)
    {
        string[] allowed = mode switch
        {
            RunnerMode.Local => ["--seats", "--turns", "--seed", "--log-level"],
            RunnerMode.Host => ["--seats", "--turns", "--seed", "--port", "--log-level"],
            _ => ["--seat", "--port", "--log-level"],
        };
        Dictionary<string, string> values = new(StringComparer.Ordinal);
        for (int index = 1; index < args.Count; index += 2)
        {
            string name = args[index];
            if (!allowed.Contains(name, StringComparer.Ordinal))
            {
                throw new FormatException("Unknown option for this mode.");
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

    /// <summary>Parses a comma-separated list of human and ai.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts only those exact names, because Enum.Parse also accepts numbers.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The seat kinds in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The option value.</param>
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
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The option value.</param>
    /// <param name="minimum">0 for a host, which may ask for a free port, and 1 for a joiner.</param>
    private static int ParsePort(string text, int minimum) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int port) && port >= minimum && port <= MaxPort
            ? port
            : throw new FormatException($"--port must be a whole number from {minimum} to {MaxPort}.");

    /// <summary>Reads the joiner's seat.</summary>
    /// <remarks>
    /// <para>Purpose: The seat is required in join mode, given as a number.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The seat ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">The option values.</param>
    private static SeatId ParseJoinSeat(Dictionary<string, string> values) =>
        values.TryGetValue("--seat", out string? text)
            ? SeatId.TryParse("seat" + text) ?? throw new FormatException("--seat must be a number from 1 to 4.")
            : throw new FormatException("The join mode needs --seat.");

    /// <summary>Parses the turn count.</summary>
    /// <remarks>
    /// <para>Purpose: Requires a plain number of at least 1.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The turn count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The option value.</param>
    private static int ParseTurns(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int turns) && turns >= 1
            ? turns
            : throw new FormatException("--turns must be a whole number of at least 1.");

    /// <summary>Parses the seed.</summary>
    /// <remarks>
    /// <para>Purpose: Requires a plain unsigned 32-bit number.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The seed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The option value.</param>
    private static uint ParseSeed(string text) =>
        uint.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out uint seed)
            ? seed
            : throw new FormatException("--seed must be a whole number from 0 to 4294967295.");

    /// <summary>Parses a log level name.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts only the logger's four lower-case names.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The option value.</param>
    private static LogLevel ParseLevel(string text) => text switch
    {
        "trace" => LogLevel.Trace,
        "debug" => LogLevel.Debug,
        "info" => LogLevel.Info,
        "error" => LogLevel.Error,
        _ => throw new FormatException("--log-level must be trace, debug, info or error."),
    };
}
