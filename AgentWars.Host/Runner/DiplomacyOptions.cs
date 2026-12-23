using AgentWars.Core.Diplomacy;

namespace AgentWars.Host.Runner;

/// <summary>Reads the console options for messages and agreements.</summary>
/// <remarks>
/// <para>Purpose: Lets the host's console set the four options that are fixed at the start of a match. AI messages and the allowances can change later through a request.</para>
/// <para>When to use: By <see cref="RunnerOptions.Parse(IReadOnlyList{string})"/> for the local and host modes.</para>
/// <para>Expected outcome: The default settings when no option is given. Otherwise the settings the options name: <c>--ai-messages on|off</c>, <c>--agreements</c> with one allowance for every kind or a list such as <c>non_aggression=exclusive,joint_action=off</c>, <c>--knocked-out-messages on|off</c> and <c>--reveal-direct on|off</c>.</para>
/// <para>Exceptions: A format exception for an unknown value, an unknown kind, or a kind named twice.</para>
/// </remarks>
public static class DiplomacyOptions
{
    /// <summary>The names of the options.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the parser of the command line accept them in the modes that play a match.</para>
    /// <para>When to use: When the allowed options of a mode are listed.</para>
    /// <para>Expected outcome: Four option names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly IReadOnlyList<string> OptionNames = ["--ai-messages", "--agreements", "--knocked-out-messages", "--reveal-direct"];

    /// <summary>Reads the options from the values of a command line.</summary>
    /// <remarks>
    /// <para>Purpose: Turns text into the settings of a match.</para>
    /// <para>When to use: Once, when the command line is parsed.</para>
    /// <para>Expected outcome: The settings, with every option that is not named at its default.</para>
    /// <para>Exceptions: An argument null exception when the values are missing, and a format exception for a bad value.</para>
    /// </remarks>
    /// <param name="values">The options of the command line by name.</param>
    public static DiplomacySettings Parse(IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        DiplomacySettings settings = DiplomacySettings.Default;
        return settings with
        {
            AiMessages = SwitchOption.Parse(values, "--ai-messages", settings.AiMessages),
            Agreements = values.TryGetValue("--agreements", out string? text) ? ParseAgreements(text) : settings.Agreements,
            KnockedOutMayMessage = SwitchOption.Parse(values, "--knocked-out-messages", settings.KnockedOutMayMessage),
            RevealDirectMessages = SwitchOption.Parse(values, "--reveal-direct", settings.RevealDirectMessages),
        };
    }

    /// <summary>Reads the allowances for agreements.</summary>
    /// <remarks>
    /// <para>Purpose: One word sets every kind, and a list of kind=allowance entries sets only the kinds it names.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The allowances, with the kinds that are not named at the default.</para>
    /// <para>Exceptions: A format exception for an unknown allowance or kind, a kind named twice, or an entry with no allowance.</para>
    /// </remarks>
    /// <param name="text">The option's text.</param>
    private static AgreementOptions ParseAgreements(string text)
    {
        if (!text.Contains('=', StringComparison.Ordinal))
        {
            return AgreementOptions.All(ParseAllowance(text));
        }

        AgreementOptions options = AgreementOptions.Default;
        HashSet<AgreementKind> named = [];
        foreach (string entry in text.Split(','))
        {
            string[] parts = entry.Split('=');
            AgreementKind kind = parts.Length == 2
                ? Enum.GetValues<AgreementKind>().Cast<AgreementKind?>().FirstOrDefault(candidate => string.Equals(AgreementNames.Of(candidate!.Value), parts[0], StringComparison.Ordinal))
                    ?? throw new FormatException($"--agreements has an unknown kind: {parts[0]}.")
                : throw new FormatException("--agreements entries must look like kind=allowance.");
            if (!named.Add(kind))
            {
                throw new FormatException($"--agreements names {parts[0]} twice.");
            }

            options = options.With(kind, ParseAllowance(parts[1]));
        }

        return options;
    }

    /// <summary>Reads one allowance.</summary>
    /// <remarks>
    /// <para>Purpose: Rejects a word that is not an allowance, such as a legacy name.</para>
    /// <para>When to use: By <see cref="ParseAgreements"/>.</para>
    /// <para>Expected outcome: Off, exclusive, limited or unlimited.</para>
    /// <para>Exceptions: A format exception for any other word.</para>
    /// </remarks>
    /// <param name="text">The word.</param>
    private static AgreementAllowance ParseAllowance(string text) =>
        AgreementNames.TryParseAllowance(text) ?? throw new FormatException("--agreements allowances must be off, exclusive, limited or unlimited.");
}
