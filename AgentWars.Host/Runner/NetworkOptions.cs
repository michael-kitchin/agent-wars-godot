using AgentWars.Core.Network;
using AgentWars.Host.Connections;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>The console options for playing between computers.</summary>
/// <remarks>
/// <para>Purpose: Holds where a host listens, which host a joiner connects to, and the password. The password comes only from the environment variable <see cref="PasswordVariable"/>, because other programs can read a command line, and it is never logged, shown or echoed.</para>
/// <para>When to use: Parsed with the other options of the host and join modes.</para>
/// <para>Expected outcome: A host listens on this computer only unless <c>--listen network</c> says otherwise.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Listen">Where a host listens.</param>
/// <param name="Address">The host a joiner connects to, with its port, or null for this computer.</param>
/// <param name="Password">The password, or null for none.</param>
public sealed record NetworkOptions(ListenScope Listen, HostAddress? Address, string? Password)
{
    /// <summary>The environment variable that holds the match password.</summary>
    /// <remarks>
    /// <para>Purpose: The only way to give the console a password.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: <c>AGENT_WARS_MATCH_PASSWORD</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string PasswordVariable = "AGENT_WARS_MATCH_PASSWORD";

    /// <summary>The names of the options of this class.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the parser of all options accept them.</para>
    /// <para>When to use: By the parser of options, for the host and join modes.</para>
    /// <para>Expected outcome: <c>--listen</c> and <c>--address</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly IReadOnlyList<string> OptionNames = ["--listen", "--address"];

    /// <summary>The options of a run that has no network.</summary>
    /// <remarks>
    /// <para>Purpose: The value of the local mode, and of a load.</para>
    /// <para>When to use: As the default.</para>
    /// <para>Expected outcome: Listens on this computer, with no password.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static NetworkOptions None { get; } = new(ListenScope.ThisComputer, null, null);

    /// <summary>Reads the options of the host and join modes.</summary>
    /// <remarks>
    /// <para>Purpose: Checks <c>--listen</c> and <c>--address</c> and reads the password from the environment.</para>
    /// <para>When to use: Once, by the parser of options.</para>
    /// <para>Expected outcome: The options. A bad value is a <see cref="FormatException"/> with one sentence that never holds the password.</para>
    /// </remarks>
    /// <param name="values">The options of the command line.</param>
    /// <param name="mode">The mode.</param>
    /// <param name="port">The port of the run, which an address without a port takes.</param>
    /// <param name="environment">Reads an environment variable.</param>
    /// <exception cref="FormatException">An option has a value that is not allowed.</exception>
    public static NetworkOptions Parse(IReadOnlyDictionary<string, string> values, RunnerMode mode, int port, Func<string, string?> environment)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(environment);
        if (mode == RunnerMode.Local)
        {
            return None;
        }

        if (mode == RunnerMode.Host && values.ContainsKey("--address"))
        {
            throw new FormatException("--address is for the join mode.");
        }

        if (mode == RunnerMode.Join && values.ContainsKey("--listen"))
        {
            throw new FormatException("--listen is for the host mode.");
        }

        ListenScope listen = values.TryGetValue("--listen", out string? scope)
            ? scope switch
            {
                "this-computer" => ListenScope.ThisComputer,
                "network" => ListenScope.EveryNetwork,
                _ => throw new FormatException("--listen must be this-computer or network."),
            }
            : ListenScope.ThisComputer;
        HostAddress? address = null;
        if (values.TryGetValue("--address", out string? text))
        {
            address = HostAddress.TryParse(text, port, out HostAddress parsed)
                ? parsed
                : throw new FormatException("--address must be a host name or an address, with an optional port, and IPv6 in brackets.");
        }

        string? password = environment(PasswordVariable);
        if (!string.IsNullOrEmpty(password) && !PasswordKey.IsUsable(password))
        {
            throw new FormatException($"The environment variable {PasswordVariable} must hold 1 to 64 characters.");
        }

        return new NetworkOptions(listen, address, string.IsNullOrEmpty(password) ? null : password);
    }
}
