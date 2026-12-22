using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Core.State;

namespace AgentWars.Host.Runner;

/// <summary>Reads the console options for matches with several people.</summary>
/// <remarks>
/// <para>Purpose: Keeps <c>--turn-timer</c>, <c>--player-drops</c>, <c>--pause-on-disconnect</c>, <c>--knocked-out-see</c> and <c>--human-beat-limit</c> out of <see cref="RunnerOptions"/>, as <see cref="BattleOptions"/> does for the battle options.</para>
/// <para>When to use: By <see cref="RunnerOptions.Parse(IReadOnlyList{string})"/> for the <c>local</c> and <c>host</c> modes. A load refuses them, because the match file holds them.</para>
/// <para>Expected outcome: The options with defaults for those that are not given: no timer, standing orders, any match, own view and 50 beats.</para>
/// <para>Exceptions: <see cref="FormatException"/> with a one-line reason for a value that is not offered.</para>
/// </remarks>
public static class HumanOptions
{
    /// <summary>The options that this class reads.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the parser of the command line allow them and the load refuse them.</para>
    /// <para>When to use: By <see cref="RunnerOptions"/> and <see cref="LoadOptions"/>.</para>
    /// <para>Expected outcome: Five names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly IReadOnlyList<string> OptionNames = ["--turn-timer", "--player-drops", "--pause-on-disconnect", "--knocked-out-see", "--human-beat-limit"];

    /// <summary>Reads the options of the humans from the values of the command line.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the text into <see cref="HumanSettings"/>.</para>
    /// <para>When to use: At startup.</para>
    /// <para>Expected outcome: The settings.</para>
    /// <para>Exceptions: <see cref="FormatException"/> for a value that is not offered.</para>
    /// </remarks>
    /// <param name="values">The options as given, by name.</param>
    public static HumanSettings Parse(IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        HumanSettings settings = HumanSettings.Default;
        return settings with
        {
            TurnTimerMinutes = values.TryGetValue("--turn-timer", out string? timer) ? ParseTimer(timer) : settings.TurnTimerMinutes,
            PlayerDrops = values.TryGetValue("--player-drops", out string? drops) ? ParseDrops(drops) : settings.PlayerDrops,
            PauseOnDisconnect = values.TryGetValue("--pause-on-disconnect", out string? pause) ? ParsePause(pause) : settings.PauseOnDisconnect,
            KnockedOutSee = values.TryGetValue("--knocked-out-see", out string? see) ? ParseSee(see) : settings.KnockedOutSee,
        };
    }

    /// <summary>Reads the beat limit between humans from the values of the command line.</summary>
    /// <remarks>
    /// <para>Purpose: The limit lives in the battle settings, so the caller puts it there.</para>
    /// <para>When to use: At startup, beside <see cref="BattleOptions.Parse"/>.</para>
    /// <para>Expected outcome: The limit, null for unlimited, and 50 when the option is not given.</para>
    /// <para>Exceptions: <see cref="FormatException"/> for a value that is not offered.</para>
    /// </remarks>
    /// <param name="values">The options as given, by name.</param>
    public static int? ParseBeatLimit(IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (!values.TryGetValue("--human-beat-limit", out string? text))
        {
            return HumanBeatLimits.DefaultLimit;
        }

        return string.Equals(text, HumanBeatLimits.Unlimited, StringComparison.Ordinal)
            ? null
            : int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int beats) && HumanBeatLimits.IsOffered(beats) && string.Equals(text, beats.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
                ? beats
                : throw new FormatException("--human-beat-limit must be 20, 30, 40, 50, 100 or unlimited.");
    }

    /// <summary>Reads a turn timer.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts "off" and the offered minutes.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The minutes, or null for off.</para>
    /// <para>Exceptions: <see cref="FormatException"/>.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static int? ParseTimer(string text) =>
        string.Equals(text, "off", StringComparison.Ordinal)
            ? null
            : int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int minutes) && HumanSettings.IsOffered(minutes) && string.Equals(text, minutes.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
                ? minutes
                : throw new FormatException("--turn-timer must be off, 2, 3, 5, 10 or 15.");

    /// <summary>Reads what a drop does.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts the two exact names.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The choice.</para>
    /// <para>Exceptions: <see cref="FormatException"/>.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static PlayerDrops ParseDrops(string text) => text switch
    {
        "standing-orders" => PlayerDrops.StandingOrders,
        "ask-host" => PlayerDrops.AskHost,
        _ => throw new FormatException("--player-drops must be standing-orders or ask-host."),
    };

    /// <summary>Reads which matches pause when nobody is connected.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts the two exact names.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The choice.</para>
    /// <para>Exceptions: <see cref="FormatException"/>.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static PauseOnDisconnect ParsePause(string text) => text switch
    {
        "any" => PauseOnDisconnect.AnyMatch,
        "all-human" => PauseOnDisconnect.AllHumanOnly,
        _ => throw new FormatException("--pause-on-disconnect must be any or all-human."),
    };

    /// <summary>Reads what a knocked-out player sees.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts the two exact names.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The choice.</para>
    /// <para>Exceptions: <see cref="FormatException"/>.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static KnockedOutSee ParseSee(string text) => text switch
    {
        "own" => KnockedOutSee.OwnView,
        "every-side" => KnockedOutSee.EverySide,
        _ => throw new FormatException("--knocked-out-see must be own or every-side."),
    };
}
