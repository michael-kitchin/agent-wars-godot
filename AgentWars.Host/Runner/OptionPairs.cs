namespace AgentWars.Host.Runner;

/// <summary>Reads the <c>--name value</c> pairs of a command line.</summary>
/// <remarks>
/// <para>Purpose: Every mode splits its arguments the same way, with the same three refusals, and the code was written twice.</para>
/// <para>When to use: By <see cref="RunnerOptions"/> and <see cref="DedicatedOptions"/>, after the mode word.</para>
/// <para>Expected outcome: The values by option name.</para>
/// <para>Exceptions: <see cref="FormatException"/> for an unknown option, a missing value or a repeated option.</para>
/// </remarks>
internal static class OptionPairs
{
    /// <summary>Splits the arguments after the mode into option names and values.</summary>
    /// <remarks>
    /// <para>Purpose: Turns <c>--turns 5 --seed 2</c> into a dictionary.</para>
    /// <para>When to use: At the start of a parse.</para>
    /// <para>Expected outcome: One entry for each option given, compared by ordinal name.</para>
    /// <para>Exceptions: <see cref="FormatException"/> when a name is not allowed in this mode, has no value, or is given twice.</para>
    /// </remarks>
    /// <param name="args">The whole command line, with the mode first.</param>
    /// <param name="allowed">The option names that this mode accepts.</param>
    public static Dictionary<string, string> Read(IReadOnlyList<string> args, IReadOnlyCollection<string> allowed)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(allowed);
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
}
