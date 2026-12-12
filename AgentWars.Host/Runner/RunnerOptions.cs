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
    /// <para>Expected outcome: A few lines of plain text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string UsageText = "Usage: AgentWars.Host local [--seats human,ai] [--turns 10] [--seed 1] [--log-level info]";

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
    /// <para>Expected outcome: Two to four entries.</para>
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

    /// <summary>The lowest log level written.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses how much the program says.</para>
    /// <para>When to use: Read by the program.</para>
    /// <para>Expected outcome: One of the logger's four levels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LogLevel LogLevel { get; init; }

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
        if (args.Count == 0 || !string.Equals(args[0], "local", StringComparison.Ordinal))
        {
            throw new FormatException("The first argument must be a mode: local.");
        }

        Dictionary<string, string> values = ReadOptions(args);
        RunnerOptions options = new()
        {
            Mode = RunnerMode.Local,
            Seats = values.TryGetValue("--seats", out string? seats) ? ParseSeats(seats) : [SeatKind.Human, SeatKind.Ai],
            Turns = values.TryGetValue("--turns", out string? turns) ? ParseTurns(turns) : 10,
            Seed = values.TryGetValue("--seed", out string? seed) ? ParseSeed(seed) : 1,
            LogLevel = values.TryGetValue("--log-level", out string? level) ? ParseLevel(level) : LogLevel.Info,
        };
        return options;
    }

    /// <summary>Reads the option names and values and checks each name.</summary>
    /// <remarks>
    /// <para>Purpose: Rejects unknown options, repeats, missing values and options the mode does not use.</para>
    /// <para>When to use: Called by <see cref="Parse"/>.</para>
    /// <para>Expected outcome: A dictionary of option names to values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="args">The program's arguments, with the mode first.</param>
    private static Dictionary<string, string> ReadOptions(IReadOnlyList<string> args)
    {
        string[] allowed = ["--seats", "--turns", "--seed", "--log-level"];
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
