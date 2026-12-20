using System.Collections.Immutable;
using AgentWars.Core.Network;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Map;

/// <summary>The launch options that join a match on another computer.</summary>
/// <remarks>
/// <para>Purpose: <c>join=&lt;address[:port]&gt;</c> opens the join screen with the address filled in and signs in at once, and <c>player=&lt;name&gt;</c> gives the name to sign in with. A password is never taken from the command line, because other programs can read it: only the environment variable that the client names supplies it.</para>
/// <para>When to use: By <see cref="MapLaunchOptions.Parse"/>, before the other options are read.</para>
/// <para>Expected outcome: The address and name, or none, with a problem for each option that could not be carried out. A clashing solo option is dropped with a problem, as the existing options do.</para>
/// <para>Exceptions: None. A bad value is a problem and is ignored, and a password is refused without ever being echoed.</para>
/// </remarks>
public sealed record NetworkLaunchOptions
{
    /// <summary>The environment variable that holds the match's password.</summary>
    public const string PasswordVariable = "AGENT_WARS_MATCH_PASSWORD";

    /// <summary>The name of the option that gives the host's address.</summary>
    private const string JoinName = "join";

    /// <summary>The name of the option that gives the player's name.</summary>
    private const string PlayerName = "player";

    /// <summary>The name that a password on the command line would have.</summary>
    private const string PasswordName = "password";

    /// <summary>The options that a join cannot share, because each starts or opens something else.</summary>
    private static readonly string[] JoinClashes =
    [
        "match", "map", "select", "battle", "busy", "recording", "recording-turn", "load", "ai-seats", "human-seats",
        "sides", "observe", "seed", "full-detail", "ai-only-battles", "beat-limit", "battles",
    ];

    /// <summary>The host to join, or null when the client does not join at the start.</summary>
    /// <remarks>
    /// <para>Purpose: <c>join=</c>.</para>
    /// <para>When to use: By the client's start-up code.</para>
    /// <para>Expected outcome: A host and port with the default port filled in, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HostAddress? Join { get; init; }

    /// <summary>The name to sign in with, or null for the saved one.</summary>
    /// <remarks>
    /// <para>Purpose: <c>player=</c>.</para>
    /// <para>When to use: With <see cref="Join"/>.</para>
    /// <para>Expected outcome: A cleaned name of 1 to 16 characters, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Player { get; init; }

    /// <summary>Takes the network options out of the arguments and checks them against the others.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps <see cref="MapLaunchOptions"/> short. The arguments that belong here, and those that clash with a join, are left out of the remaining list so that the solo parser never sees them.</para>
    /// <para>When to use: First in <see cref="MapLaunchOptions.Parse"/>.</para>
    /// <para>Expected outcome: The options and the arguments for the solo parser. A password argument is dropped with a problem that does not repeat its value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The arguments after <c>--</c>.</param>
    /// <param name="problems">Receives a sentence for each option that could not be used.</param>
    public static (NetworkLaunchOptions Options, List<string> Remaining) Take(IEnumerable<string> arguments, ImmutableArray<string>.Builder problems)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(problems);
        List<string> rest = [];
        string? joinValue = null;
        string? playerValue = null;
        foreach (string argument in arguments)
        {
            string name = NameOf(argument);
            if (name == JoinName)
            {
                joinValue = argument[(argument.IndexOf('=', StringComparison.Ordinal) + 1)..];
            }
            else if (name == PlayerName)
            {
                playerValue = argument[(argument.IndexOf('=', StringComparison.Ordinal) + 1)..];
            }
            else if (name == PasswordName)
            {
                // The value is never echoed, and the argument never reaches the other parser, which would quote it.
                problems.Add($"Bad option 'password'. A password on the command line can be read by other programs. Set the environment variable {PasswordVariable} instead. It is ignored.");
            }
            else
            {
                rest.Add(argument);
            }
        }

        HostAddress? address = null;
        if (joinValue is not null)
        {
            if (HostAddress.TryParse(joinValue, HostAddress.DefaultPort, out HostAddress parsed))
            {
                address = parsed;
            }
            else
            {
                // The text may hold a name that the player did not mean to share, so only the option's name is given.
                problems.Add("Bad option 'join'. Use a name or an IP address with an optional port, such as 192.168.1.20:47800. It is ignored.");
            }
        }

        string? player = null;
        if (playerValue is not null)
        {
            string cleaned = Nicknames.Normalize(playerValue);
            if (address is null)
            {
                problems.Add("Bad option 'player'. It needs a valid join=<address>. It is ignored.");
            }
            else if (cleaned.Length == 0)
            {
                problems.Add($"Bad option 'player'. A name has 1 to {Nicknames.MaxLength} characters and is not 'you', 'your' or 'neutral'. The saved name is used.");
            }
            else
            {
                player = cleaned;
            }
        }

        if (address is not null)
        {
            foreach (string clash in JoinClashes.Where(name => rest.Any(argument => NameOf(argument) == name)))
            {
                problems.Add($"Bad option '{clash}'. It cannot be used with join=. The match is joined and it is ignored.");
            }

            rest = [.. rest.Where(argument => !JoinClashes.Contains(NameOf(argument), StringComparer.Ordinal))];
        }

        return (new NetworkLaunchOptions { Join = address, Player = player }, rest);
    }

    /// <summary>Gives the lowercase name of an argument.</summary>
    /// <remarks>
    /// <para>Purpose: One reading of <c>name=value</c> for every check.</para>
    /// <para>When to use: By <see cref="Take"/>.</para>
    /// <para>Expected outcome: The name, or an empty text for an argument with no name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="argument">The argument.</param>
    private static string NameOf(string argument)
    {
        int equals = argument.IndexOf('=', StringComparison.Ordinal);
        return equals > 0 ? argument[..equals].ToLowerInvariant() : string.Empty;
    }
}
