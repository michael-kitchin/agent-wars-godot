using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Map;

/// <summary>The launch options that turn AI-only battles on for the match that the command line starts.</summary>
/// <remarks>
/// <para>Purpose: Holds <c>ai-only-battles</c> and <c>beat-limit</c>, reads them with the console's values, and checks their clashes in one place, so that <see cref="MapLaunchOptions"/> needs one property and one call for them.</para>
/// <para>When to use: <see cref="MapLaunchOptions.Parse"/> reads them. The client applies them to the lobby model of <c>match=</c> only, because the New game button resets the options and a match started later follows the new-game screen.</para>
/// <para>Expected outcome: AI-only battles are off unless a mode other than none was given with <c>match=</c> and <c>observe=on</c>, although a new game on the new-game screen starts with them on.</para>
/// <para>Exceptions: None. A bad value is a problem that the caller shows, and the option is ignored.</para>
/// </remarks>
public sealed record BattleLaunchOptions
{
    /// <summary>The option's name for the mode.</summary>
    public const string ModeName = "ai-only-battles";

    /// <summary>The option's name for the limit.</summary>
    public const string LimitName = "beat-limit";

    /// <summary>The name of the option that says whether a player is offered battles.</summary>
    /// <remarks>
    /// <para>Purpose: Unattended runs press Ready by themselves and would stop at the battles list.</para>
    /// <para>When to use: As the launch option's name.</para>
    /// <para>Expected outcome: <c>battles</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string HumansName = "battles";

    /// <summary>The mode, none unless given.</summary>
    public AiOnlyBattles Mode { get; init; } = AiOnlyBattles.None;

    /// <summary>The limit of beats, with null for no limit.</summary>
    public int? BeatLimit { get; init; } = AiOnlyBeatLimit.DefaultLimit;

    /// <summary>What the launch says about battles for a played seat, or null to leave the default.</summary>
    /// <remarks>
    /// <para>Purpose: <c>battles=off</c> gives <see cref="HumanBattles.Off"/>, <c>battles=on</c> gives <see cref="HumanBattles.HumanAgainstAi"/>, and <c>measure=</c> always gives <see cref="HumanBattles.Off"/>, because a battle would cover the views that are measured. It does not change the remembered "Offer tactical battles" setting.</para>
    /// <para>When to use: Read by <see cref="Applied"/>.</para>
    /// <para>Expected outcome: Null when the launch says nothing and does not measure.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HumanBattles? Humans { get; init; }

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
        string? humansValue = null;
        foreach (string argument in arguments)
        {
            int equals = argument.IndexOf('=', StringComparison.Ordinal);
            string name = equals > 0 ? argument[..equals].ToLowerInvariant() : string.Empty;
            string value = equals > 0 ? argument[(equals + 1)..] : string.Empty;
            if (name == ModeName)
            {
                mode = ReadMode(value, problems) ?? mode;
            }
            else if (name == HumansName)
            {
                humansValue = value;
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
        HumanBattles? humans = ReadHumans(humansValue, others, problems);
        if (needsMatch && !CheckClashes(others, problems, ModeName, ModeClash))
        {
            mode = null;
            limitGiven = false;
        }

        if (limitGiven && !needsMatch)
        {
            limitGiven = false;
        }

        BattleLaunchOptions battles = new() { Mode = mode ?? AiOnlyBattles.None, BeatLimit = limitGiven ? limit : AiOnlyBeatLimit.DefaultLimit, Humans = others.Contains("measure") ? HumanBattles.Off : humans };
        return (options with { Battles = battles }, rest);
    }

    /// <summary>Puts the options into the lobby model of a launch match.</summary>
    /// <remarks>
    /// <para>Purpose: The match that <c>match=</c> starts follows the launch options, and any other match follows the new-game screen.</para>
    /// <para>When to use: Just before <c>match=</c> starts the match.</para>
    /// <para>Expected outcome: The model with the launch's mode, which is none unless one was given, whatever the new-game screen starts with. The limit and the battles for a player are set when the launch names them.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the model is null.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    public LobbyModel Applied(LobbyModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        LobbyOptions options = model.Options with { AiOnlyBattles = Mode, BeatLimit = Mode == AiOnlyBattles.None ? model.Options.BeatLimit : BeatLimit };
        return model.WithOptions(Humans is { } humans ? options with { WithHumans = humans } : options);
    }

    /// <summary>Reads the <c>battles</c> option and checks what it clashes with.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="HumanBattles.Off"/> or <see cref="HumanBattles.HumanAgainstAi"/> for a good value. The option is a problem, with any value, with a recording, with a saved match, without a match and with an observer, and <c>on</c> is a problem with measure=.</para>
    /// <para>When to use: Once for each launch.</para>
    /// <para>Expected outcome: The setting, or null with a problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The value, or null when the option was not given.</param>
    /// <param name="others">The names of the other options.</param>
    /// <param name="problems">Where problems are added.</param>
    private static HumanBattles? ReadHumans(string? value, HashSet<string> others, ImmutableArray<string>.Builder problems)
    {
        if (value is null)
        {
            return null;
        }

        HumanBattles? read = value switch
        {
            "on" => HumanBattles.HumanAgainstAi,
            "off" => HumanBattles.Off,
            _ => null,
        };
        if (read is null)
        {
            problems.Add($"Bad option '{HumansName}={value}'. Use on or off. It is ignored.");
            return null;
        }

        return CheckClashes(others, problems, HumansName, own => HumansClash(own, read.Value)) ? read : null;
    }

    /// <summary>Gives the clash of <c>battles</c> with the other options.</summary>
    /// <remarks>
    /// <para>Purpose: Observed matches keep their battles off, and a battle would cover the views that measure= takes.</para>
    /// <para>When to use: As the option's own clash check.</para>
    /// <para>Expected outcome: The sentence of the problem, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="others">The names of the other options.</param>
    /// <param name="value">The value read.</param>
    private static string? HumansClash(HashSet<string> others, HumanBattles value) =>
        others.Contains("observe=on")
            ? "It cannot be used with observe=on, because nobody plays a seat then and an observed match keeps its battles off."
            : value != HumanBattles.Off && others.Contains("measure")
                ? "It cannot be on with measure=, because a battle would cover the views that are measured."
                : null;

    /// <summary>Gives the clash of <c>ai-only-battles</c> with the other options.</summary>
    /// <remarks>
    /// <para>Purpose: A battle would cover measured views, and only an observer answers a battle between AI seats.</para>
    /// <para>When to use: As the option's own clash check.</para>
    /// <para>Expected outcome: The sentence of the problem, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="others">The names of the other options.</param>
    private static string? ModeClash(HashSet<string> others) =>
        others.Contains("measure")
            ? "It cannot be used with measure=, because a battle would cover the views that are measured."
            : !others.Contains("observe=on") ? "It needs observe=on, because only an observer answers a battle between AI seats." : null;

    /// <summary>Checks the clashes that every battle option has, then the option's own.</summary>
    /// <remarks>
    /// <para>Purpose: One order for both options: recording, load, no match, then the option's own rules. A saved match keeps its own battle settings.</para>
    /// <para>When to use: When an option that needs a match is given.</para>
    /// <para>Expected outcome: True when nothing clashes, otherwise a problem is added.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="others">The names of the other options.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <param name="option">The option's name.</param>
    /// <param name="own">Gives the option's own clash, or null.</param>
    private static bool CheckClashes(HashSet<string> others, ImmutableArray<string>.Builder problems, string option, Func<HashSet<string>, string?> own)
    {
        string? text = others.Contains("recording") ? "It cannot be used with recording=."
            : others.Contains("load") ? "It cannot be used with load=, because a saved match keeps its own battle settings."
            : !others.Contains("match") ? "It needs match=<map>."
            : own(others);
        if (text is null)
        {
            return true;
        }

        problems.Add($"Bad option '{option}'. {text} It is ignored.");
        return false;
    }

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
