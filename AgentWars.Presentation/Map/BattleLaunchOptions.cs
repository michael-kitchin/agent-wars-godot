using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Map;

/// <summary>The launch options that turn AI-only battles on for the match that the command line starts.</summary>
/// <remarks>
/// <para>Purpose: Holds <c>ai-only-battles</c> and <c>beat-limit</c>, reads them with the console's values, and checks their clashes in one place, so that <see cref="MapLaunchOptions"/> needs one property and one call for them.</para>
/// <para>When to use: <see cref="MapLaunchOptions.Parse"/> reads them. The client applies them to the lobby model of <c>match=</c> only, because the New game button resets the options and a match started later follows the new-game screen.</para>
/// <para>Expected outcome: Battles are off unless a mode other than none was given with <c>match=</c> and <c>observe=on</c>.</para>
/// <para>Exceptions: None. A bad value is a problem that the caller shows, and the option is ignored.</para>
/// </remarks>
public sealed record BattleLaunchOptions
{
    /// <summary>The option's name for the mode.</summary>
    public const string ModeName = "ai-only-battles";

    /// <summary>The option's name for the limit.</summary>
    public const string LimitName = "beat-limit";

    /// <summary>The mode, none unless given.</summary>
    public AiOnlyBattles Mode { get; init; } = AiOnlyBattles.None;

    /// <summary>The limit of beats, with null for no limit.</summary>
    public int? BeatLimit { get; init; } = AiOnlyBeatLimit.DefaultLimit;

    /// <summary>Takes the battle options out of the arguments and checks them against the others.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the whole rule in one place. A bad value, a limit without a mode, a mode without <c>match=</c> or <c>observe=on</c>, and a clash with <c>recording=</c> or, for the mode, <c>measure=</c> are problems, and the option is ignored.</para>
    /// <para>When to use: By <see cref="MapLaunchOptions.Parse"/>, before it reads the other arguments.</para>
    /// <para>Expected outcome: The options with the battle options set, and the arguments that are left.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when an argument is null.</para>
    /// </remarks>
    /// <param name="options">The options so far.</param>
    /// <param name="arguments">The arguments.</param>
    /// <param name="problems">Where problems are added.</param>
    public static (MapLaunchOptions Options, List<string> Remaining) Take(MapLaunchOptions options, IEnumerable<string> arguments, ImmutableArray<string>.Builder problems)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(problems);
        List<string> rest = [];
        AiOnlyBattles? mode = null;
        int? limit = AiOnlyBeatLimit.DefaultLimit;
        bool limitGiven = false;
        HashSet<string> others = [];
        foreach (string argument in arguments)
        {
            int equals = argument.IndexOf('=', StringComparison.Ordinal);
            string name = equals > 0 ? argument[..equals].ToLowerInvariant() : string.Empty;
            string value = equals > 0 ? argument[(equals + 1)..] : string.Empty;
            if (name == ModeName)
            {
                mode = ReadMode(value, problems) ?? mode;
            }
            else if (name == LimitName)
            {
                (bool ok, int? read) = ReadLimit(value, problems);
                limitGiven |= ok;
                limit = ok ? read : limit;
            }
            else
            {
                others.Add(name);
                if (string.Equals(argument, "observe=on", StringComparison.OrdinalIgnoreCase))
                {
                    others.Add("observe=on");
                }

                rest.Add(argument);
            }
        }

        if (limitGiven && (mode ?? AiOnlyBattles.None) == AiOnlyBattles.None)
        {
            problems.Add("Bad option 'beat-limit'. It needs ai-only-battles with a mode other than none. It is ignored.");
            limitGiven = false;
        }

        bool needsMatch = mode is not null && mode != AiOnlyBattles.None;
        if (needsMatch && !CheckClashes(others, problems))
        {
            mode = null;
            limitGiven = false;
        }

        if (limitGiven && !needsMatch)
        {
            limitGiven = false;
        }

        BattleLaunchOptions battles = new() { Mode = mode ?? AiOnlyBattles.None, BeatLimit = limitGiven ? limit : AiOnlyBeatLimit.DefaultLimit };
        return (options with { Battles = battles }, rest);
    }

    /// <summary>Puts the options into the lobby model of a launch match.</summary>
    /// <remarks>
    /// <para>Purpose: The match that <c>match=</c> starts follows the launch options, and any other match follows the new-game screen.</para>
    /// <para>When to use: Just before <c>match=</c> starts the match.</para>
    /// <para>Expected outcome: The model with the mode and the limit set, or the same model when no mode was given.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the model is null.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    public LobbyModel Applied(LobbyModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return Mode == AiOnlyBattles.None ? model : model.WithOptions(model.Options with { AiOnlyBattles = Mode, BeatLimit = BeatLimit });
    }

    /// <summary>Checks the mode against the other options of the command line.</summary>
    /// <param name="others">The names of the other arguments, and <c>observe=on</c> when it was given.</param>
    /// <param name="problems">Where problems are added.</param>
    private static bool CheckClashes(HashSet<string> others, ImmutableArray<string>.Builder problems)
    {
        if (others.Contains("recording"))
        {
            problems.Add("Bad option 'ai-only-battles'. It cannot be used with recording=. It is ignored.");
        }
        else if (others.Contains("load"))
        {
            problems.Add("Bad option 'ai-only-battles'. It cannot be used with load=, because a saved match keeps its own battle settings. It is ignored.");
        }
        else if (!others.Contains("match"))
        {
            problems.Add("Bad option 'ai-only-battles'. It needs match=<map>. It is ignored.");
        }
        else if (others.Contains("measure"))
        {
            problems.Add("Bad option 'ai-only-battles'. It cannot be used with measure=, because a battle would cover the views that are measured. It is ignored.");
        }
        else if (!others.Contains("observe=on"))
        {
            problems.Add("Bad option 'ai-only-battles'. It needs observe=on, because only an observer answers a battle between AI seats. It is ignored.");
        }
        else
        {
            return true;
        }

        return false;
    }

    /// <summary>Reads a mode.</summary>
    /// <param name="value">The text.</param>
    /// <param name="problems">Where a problem is added.</param>
    private static AiOnlyBattles? ReadMode(string value, ImmutableArray<string>.Builder problems)
    {
        foreach (AiOnlyBattles mode in Enum.GetValues<AiOnlyBattles>())
        {
            if (string.Equals(AiOnlyBattleModes.ToStored(mode), value, StringComparison.Ordinal))
            {
                return mode;
            }
        }

        problems.Add($"Bad option 'ai-only-battles={value}'. Use none, balanced, unbalanced or random. It is ignored.");
        return null;
    }

    /// <summary>Reads a limit.</summary>
    /// <param name="value">The text.</param>
    /// <param name="problems">Where a problem is added.</param>
    private static (bool Ok, int? Limit) ReadLimit(string value, ImmutableArray<string>.Builder problems)
    {
        if (string.Equals(value, AiOnlyBeatLimit.Unlimited, StringComparison.Ordinal))
        {
            return (true, null);
        }

        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int parsed) && AiOnlyBeatLimit.FromStored(value) == parsed)
        {
            return (true, parsed);
        }

        problems.Add($"Bad option 'beat-limit={value}'. Use 20, 30, 40, 50, 100 or unlimited. It is ignored.");
        return (false, null);
    }
}
