using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Runner;

/// <summary>What the command line says about loading a saved match.</summary>
/// <remarks>
/// <para>Purpose: Reads <c>--load</c>, <c>--ai-seats</c> and <c>--human-seats</c>, and refuses every option that the match file already holds.</para>
/// <para>When to use: By <see cref="RunnerOptions.Parse(IReadOnlyList{string})"/> for the local and host modes.</para>
/// <para>Expected outcome: Null when <c>--load</c> is absent. The seat lists are checked for numbers, repeats and overlap. How many seats the file has is checked later, after the file is read.</para>
/// <para>Exceptions: <see cref="FormatException"/> for an option that cannot go with <c>--load</c>, or a seat option without it.</para>
/// </remarks>
/// <param name="File">The match file to load.</param>
/// <param name="AiSeats">The human seats that go to an AI commander.</param>
/// <param name="HumanSeats">The AI seats that go back to a person.</param>
/// <param name="ModelValues">The values of the model options, which are counted once the file's seats are known.</param>
public sealed record LoadOptions(string File, ImmutableArray<SeatId> AiSeats, ImmutableArray<SeatId> HumanSeats, ImmutableDictionary<string, string> ModelValues)
{
    /// <summary>The options that this class reads.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the parser accept them in the local and host modes.</para>
    /// <para>When to use: When the allowed options of a mode are listed.</para>
    /// <para>Expected outcome: Three names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> OptionNames = ["--load", "--ai-seats", "--human-seats"];

    /// <summary>The options that the match file already decides.</summary>
    private static readonly string[] Refused = ["--seats", "--map", "--seed", "--ai-doctrines", "--sight-cues", "--step-losses", .. DiplomacyOptions.OptionNames, .. BattleOptions.OptionNames, .. HumanOptions.OptionNames];

    /// <summary>Reads the load options from the parsed values.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the rules of the load options in one place.</para>
    /// <para>When to use: Once per command line.</para>
    /// <para>Expected outcome: The options, or null without <c>--load</c>.</para>
    /// <para>Exceptions: <see cref="FormatException"/> as the class describes.</para>
    /// </remarks>
    /// <param name="values">The option values by name.</param>
    public static LoadOptions? Parse(IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (!values.TryGetValue("--load", out string? file))
        {
            foreach (string name in new[] { "--ai-seats", "--human-seats" })
            {
                if (values.ContainsKey(name))
                {
                    throw new FormatException($"{name} needs --load.");
                }
            }

            return null;
        }

        foreach (string name in Refused)
        {
            if (values.ContainsKey(name))
            {
                throw new FormatException($"{name} cannot be used with --load, because the match file already holds it.");
            }
        }

        ImmutableArray<SeatId> ai = values.TryGetValue("--ai-seats", out string? aiText) ? Seats("--ai-seats", aiText) : [];
        ImmutableArray<SeatId> human = values.TryGetValue("--human-seats", out string? humanText) ? Seats("--human-seats", humanText) : [];
        if (ai.Intersect(human).FirstOrDefault() is { } both && both != default)
        {
            throw new FormatException($"{both} is in both --ai-seats and --human-seats.");
        }

        ImmutableDictionary<string, string> models = values.Where(pair => ModelOptions.OptionNames.Contains(pair.Key, StringComparer.Ordinal)).ToImmutableDictionary(StringComparer.Ordinal);
        return new LoadOptions(file, ai, human, models);
    }

    /// <summary>Reads a list of seat numbers.</summary>
    /// <remarks>
    /// <para>Purpose: Serves both seat options.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The seats in the order given.</para>
    /// <para>Exceptions: A format exception for anything but different numbers from 1 to the most seats.</para>
    /// </remarks>
    private static ImmutableArray<SeatId> Seats(string name, string text)
    {
        List<SeatId> seats = [];
        foreach (string part in text.Split(',').Select(part => part.Trim()))
        {
            SeatId? seat = int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? SeatId.TryParse("seat" + part) : null;
            if (seat is not { } found || number < 1 || number > SeatList.MaxSeats)
            {
                throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"{name} must list seat numbers from 1 to {SeatList.MaxSeats}, such as 2,3."));
            }

            if (seats.Contains(found))
            {
                throw new FormatException($"{name} names {found} more than once.");
            }

            seats.Add(found);
        }

        return [.. seats];
    }
}
