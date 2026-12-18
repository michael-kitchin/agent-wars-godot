namespace AgentWars.Host.Runner;

/// <summary>Reads the <c>--full-detail</c> option.</summary>
/// <remarks>
/// <para>Purpose: Keeps the switch's parsing out of <see cref="RunnerOptions"/>.</para>
/// <para>When to use: By <see cref="RunnerOptions.Parse(IReadOnlyList{string})"/>.</para>
/// <para>Expected outcome: False when the option is not given, and the switch's value otherwise.</para>
/// <para>Exceptions: <see cref="FormatException"/> for a value other than on or off.</para>
/// </remarks>
internal static class FullDetailOption
{
    /// <summary>Reads the option.</summary>
    /// <remarks>
    /// <para>Purpose: <c>--full-detail on|off</c>.</para>
    /// <para>When to use: After the options were split into names and values.</para>
    /// <para>Expected outcome: On means the match file also holds every prompt, reply and random draw.</para>
    /// <para>Exceptions: <see cref="FormatException"/> for a value other than on or off.</para>
    /// </remarks>
    /// <param name="values">The option values by name.</param>
    public static bool Parse(IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (!values.TryGetValue("--full-detail", out string? text))
        {
            return false;
        }

        return text switch
        {
            "on" => true,
            "off" => false,
            _ => throw new FormatException("--full-detail must be on or off."),
        };
    }
}
