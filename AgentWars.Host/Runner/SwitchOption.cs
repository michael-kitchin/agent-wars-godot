namespace AgentWars.Host.Runner;

/// <summary>Reads an <c>on|off</c> option such as <c>--full-detail</c> or <c>--sight-cues</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the runner, diplomacy and dedicated settings options one reading of a simple switch.</para>
/// <para>When to use: By <see cref="RunnerOptions.Parse(IReadOnlyList{string})"/>, <see cref="DiplomacyOptions"/> and <see cref="DedicatedSettings"/>.</para>
/// <para>Expected outcome: The fallback when the option is not given, and the switch's value otherwise.</para>
/// <para>Exceptions: <see cref="FormatException"/> for a value other than on or off.</para>
/// </remarks>
internal static class SwitchOption
{
    /// <summary>Reads the option.</summary>
    /// <remarks>
    /// <para>Purpose: <c>--name on|off</c>.</para>
    /// <para>When to use: After the options were split into names and values.</para>
    /// <para>Expected outcome: True for on and false for off.</para>
    /// <para>Exceptions: <see cref="FormatException"/> for a value other than on or off.</para>
    /// </remarks>
    /// <param name="values">The option values by name.</param>
    /// <param name="name">The option's name, with its dashes.</param>
    /// <param name="fallback">The value when the option is not given.</param>
    public static bool Parse(IReadOnlyDictionary<string, string> values, string name, bool fallback)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (!values.TryGetValue(name, out string? text))
        {
            return fallback;
        }

        return text switch
        {
            "on" => true,
            "off" => false,
            _ => throw new FormatException($"{name} must be on or off."),
        };
    }
}
