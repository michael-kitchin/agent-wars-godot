using System.Globalization;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Battles;

/// <summary>The beat limit of a battle between two humans.</summary>
/// <remarks>
/// <para>Purpose: Names the offered limits and reads and writes them as text, apart from <see cref="AiOnlyBeatLimit"/>, because the two limits have different defaults and a missing value means something else for each.</para>
/// <para>When to use: By the match file, the console options and the screens that list the choices.</para>
/// <para>Expected outcome: A limit is a number of beats, or null for none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HumanBeatLimits
{
    /// <summary>The limit that a match gets when it names none, and that a match file without the key reads as.</summary>
    /// <remarks>
    /// <para>Purpose: Fifty rarely cuts off a battle that is still being fought.</para>
    /// <para>When to use: As the default of <see cref="BattleSettings.HumanBeatLimit"/>.</para>
    /// <para>Expected outcome: 50.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int DefaultLimit = 50;

    /// <summary>The text of no limit, in a match file and a console option.</summary>
    /// <remarks>
    /// <para>Purpose: The same word as <see cref="AiOnlyBeatLimit.Unlimited"/>.</para>
    /// <para>When to use: When the limit is written or read.</para>
    /// <para>Expected outcome: "unlimited".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Unlimited = AiOnlyBeatLimit.Unlimited;

    /// <summary>The numbers of beats that are offered.</summary>
    /// <remarks>
    /// <para>Purpose: The list that players already know from the AI-only limit.</para>
    /// <para>When to use: By <see cref="IsOffered"/>.</para>
    /// <para>Expected outcome: 20, 30, 40, 50 and 100.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<int> Offered { get; } = [20, 30, 40, 50, 100];

    /// <summary>Tells whether a number of beats is offered.</summary>
    /// <remarks>
    /// <para>Purpose: Lets every gate refuse a number that is not offered.</para>
    /// <para>When to use: Before a limit is accepted.</para>
    /// <para>Expected outcome: True for a listed number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beats">The number to check.</param>
    public static bool IsOffered(int beats) => Offered.Contains(beats);

    /// <summary>Reads the limit that a file stores.</summary>
    /// <remarks>
    /// <para>Purpose: A missing key is the default, unlike <see cref="AiOnlyBeatLimit.FromStored"/>, which reads a missing key as no limit.</para>
    /// <para>When to use: When a match file is read.</para>
    /// <para>Expected outcome: The default for null, null for "unlimited", and the number for an offered number.</para>
    /// <para>Exceptions: <see cref="FormatException"/> for any other text.</para>
    /// </remarks>
    /// <param name="text">The stored text, or null when the key is missing.</param>
    public static int? FromStored(string? text)
    {
        GameLog.Trace("Reading a stored human beat limit");
        if (text is null)
        {
            return DefaultLimit;
        }

        if (string.Equals(text, Unlimited, StringComparison.Ordinal))
        {
            return null;
        }

        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int parsed) && IsOffered(parsed)
            ? parsed
            : throw new FormatException("The stored human beat limit is not one of the offered limits.");
    }

    /// <summary>Writes a limit as text.</summary>
    /// <remarks>
    /// <para>Purpose: The text that <see cref="FromStored"/> reads.</para>
    /// <para>When to use: When a match file is written.</para>
    /// <para>Expected outcome: The number, or "unlimited" for null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="limit">The limit.</param>
    public static string ToStored(int? limit) => limit is { } number ? number.ToString(CultureInfo.InvariantCulture) : Unlimited;
}
