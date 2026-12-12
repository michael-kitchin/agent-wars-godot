using System.Globalization;

namespace HexToy.Logic;

/// <summary>The command-line choices of one copy of the toy.</summary>
/// <remarks>
/// <para>Purpose: Holds the role and port after they have been checked, so later code never re-parses text.</para>
/// <para>When to use: Build it with <see cref="Parse"/> from the arguments after <c>--</c>.</para>
/// <para>Expected outcome: An immutable value; <see cref="Parse"/> only returns ports from 1 to 65535.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Role">The part this copy plays.</param>
/// <param name="Port">The loopback port to listen on or connect to.</param>
public sealed record LaunchOptions(PeerRole Role, int Port)
{
    /// <summary>The port used when none is given.</summary>
    /// <remarks>
    /// <para>Purpose: Lets two copies find each other without a port argument.</para>
    /// <para>When to use: When no <c>--port=</c> argument is given.</para>
    /// <para>Expected outcome: The fixed port 47820.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int DefaultPort = 47820;

    /// <summary>Start of the argument that sets the role.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the argument's spelling in one place.</para>
    /// <para>When to use: Only from <see cref="Parse"/>.</para>
    /// <para>Expected outcome: Everything after it is the role's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string RolePrefix = "--role=";

    /// <summary>Start of the argument that sets the port.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the argument's spelling in one place.</para>
    /// <para>When to use: Only from <see cref="Parse"/>.</para>
    /// <para>Expected outcome: Everything after it is the port number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string PortPrefix = "--port=";

    /// <summary>Reads the role and port from command-line arguments.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts <c>--role=host</c>, <c>--role=join</c> and <c>--port=N</c>, and rejects everything else, so a typo is never silently ignored.</para>
    /// <para>When to use: Once at startup, with the user arguments Godot passes after <c>--</c>.</para>
    /// <para>Expected outcome: Options that default to <see cref="PeerRole.Solo"/> and port 47820.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The argument list is null.</exception>
    /// <exception cref="ArgumentException">An argument is unknown, a role is unknown, or a port is not a number from 1 to 65535. The message names the argument.</exception>
    public static LaunchOptions Parse(IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        PeerRole role = PeerRole.Solo;
        int port = DefaultPort;
        foreach (string argument in arguments)
        {
            if (argument.StartsWith(RolePrefix, StringComparison.Ordinal))
            {
                role = ParseRole(argument, argument[RolePrefix.Length..]);
            }
            else if (argument.StartsWith(PortPrefix, StringComparison.Ordinal))
            {
                port = ParsePort(argument, argument[PortPrefix.Length..]);
            }
            else
            {
                throw new ArgumentException($"Unknown argument: {argument}", nameof(arguments));
            }
        }

        return new LaunchOptions(role, port);
    }

    /// <summary>Turns the text after <c>--role=</c> into a role.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts only <c>host</c> and <c>join</c>.</para>
    /// <para>When to use: Only from <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The matching role.</para>
    /// </remarks>
    /// <exception cref="ArgumentException">The text is neither role.</exception>
    private static PeerRole ParseRole(string argument, string text) => text switch
    {
        "host" => PeerRole.Host,
        "join" => PeerRole.Join,
        _ => throw new ArgumentException($"Unknown role in argument: {argument}", nameof(argument)),
    };

    /// <summary>Turns the text after <c>--port=</c> into a port number.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts plain digits that fit a port, so signs and spaces are rejected.</para>
    /// <para>When to use: Only from <see cref="Parse"/>.</para>
    /// <para>Expected outcome: A number from 1 to 65535.</para>
    /// </remarks>
    /// <exception cref="ArgumentException">The text is not a number from 1 to 65535.</exception>
    private static int ParsePort(string argument, string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int port) && port is >= 1 and <= 65535
            ? port
            : throw new ArgumentException($"Port out of range in argument: {argument}", nameof(argument));
}
