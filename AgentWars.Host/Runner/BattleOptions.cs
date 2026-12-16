using System.Globalization;
using AgentWars.Core.Battles;

namespace AgentWars.Host.Runner;

/// <summary>Reads the console options for tactical battles.</summary>
/// <remarks>
/// <para>Purpose: Keeps the three battle options of the command line, with their checks, beside <see cref="DiplomacyOptions"/>.</para>
/// <para>When to use: By <see cref="RunnerOptions.Parse(IReadOnlyList{string})"/> for the local and host modes.</para>
/// <para>Expected outcome: The battle settings, which are off when no option is given.</para>
/// <para>Exceptions: A format exception for a bad value.</para>
/// </remarks>
public static class BattleOptions
{
    /// <summary>The names of the options.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the parser accept them in the modes that play a match.</para>
    /// <para>When to use: When the allowed options of a mode are listed.</para>
    /// <para>Expected outcome: The three names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly IReadOnlyList<string> OptionNames = ["--ai-only-battles", "--beat-limit", "--battles"];

    /// <summary>Reads the battle settings from the options that were given.</summary>
    /// <remarks>
    /// <para>Purpose: AI-only battles default to none, the beat limit to 30 and battles with humans to off.</para>
    /// <para>When to use: Once, when the options are parsed.</para>
    /// <para>Expected outcome: The settings.</para>
    /// <para>Exceptions: A format exception when a value is not one the option takes.</para>
    /// </remarks>
    /// <param name="values">The raw text of each option given, by name.</param>
    public static BattleSettings Parse(IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new BattleSettings(
            values.TryGetValue("--ai-only-battles", out string? mode) ? ParseMode(mode) : AiOnlyBattles.None,
            values.TryGetValue("--beat-limit", out string? limit) ? ParseLimit(limit) : AiOnlyBeatLimit.DefaultLimit,
            values.TryGetValue("--battles", out string? humans) ? ParseHumans(humans) : HumanBattles.Off);
    }

    /// <summary>Reads the mode of AI-only battles.</summary>
    /// <remarks>
    /// <para>Purpose: Takes none, balanced, unbalanced or random.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The mode.</para>
    /// <para>Exceptions: A format exception for any other text.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static AiOnlyBattles ParseMode(string text) =>
        Enum.GetValues<AiOnlyBattles>().Cast<AiOnlyBattles?>().FirstOrDefault(mode => string.Equals(AiOnlyBattleModes.ToStored(mode!.Value), text, StringComparison.Ordinal))
            ?? throw new FormatException("--ai-only-battles must be none, balanced, unbalanced or random.");

    /// <summary>Reads the beat limit.</summary>
    /// <remarks>
    /// <para>Purpose: Takes 20, 30, 40, 50, 100 or unlimited, which is no limit.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The limit, or null for unlimited.</para>
    /// <para>Exceptions: A format exception for any other text.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static int? ParseLimit(string text) =>
        string.Equals(text, AiOnlyBeatLimit.Unlimited, StringComparison.Ordinal)
            ? null
            : AiOnlyBeatLimit.FromStored(text) is { } limit && string.Equals(limit.ToString(CultureInfo.InvariantCulture), text, StringComparison.Ordinal)
                ? limit
                : throw new FormatException("--beat-limit must be 20, 30, 40, 50, 100 or unlimited.");

    /// <summary>Reads the mode of battles with humans.</summary>
    /// <remarks>
    /// <para>Purpose: Takes off, human-vs-ai or every.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The mode.</para>
    /// <para>Exceptions: A format exception for any other text.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static HumanBattles ParseHumans(string text) => text switch
    {
        "off" => HumanBattles.Off,
        "human-vs-ai" => HumanBattles.HumanAgainstAi,
        "every" => HumanBattles.Every,
        _ => throw new FormatException("--battles must be off, human-vs-ai or every."),
    };
}
