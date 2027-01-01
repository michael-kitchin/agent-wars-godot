using System.Reflection;

namespace AgentWars.Host.Protocol;

/// <summary>The two versions that a sign-in compares.</summary>
/// <remarks>
/// <para>Purpose: Names the protocol number and the game's version once, for the host and for every client program, because both read them from this assembly.</para>
/// <para>When to use: By the gate, the sign-in client and the texts of the refusals.</para>
/// <para>Expected outcome: A protocol number that rises when the messages change in a way that an older program cannot read, and a version without the commit suffix of the build.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SignInProtocol
{
    /// <summary>The number of this protocol.</summary>
    /// <remarks>
    /// <para>Purpose: Lets two programs of the same game version still refuse each other when the messages differ.</para>
    /// <para>When to use: Raise it when a message changes shape, a message is added or a goodbye reason is added. It rose to two for the goodbye reason that says an error on the host ended the match, for the messages that ask the host for the steps of a replay and answer them, and for the messages that ask the host for the beats of a tactical battle and answer them. It rose to three for the message that sends many build edits at once, to four when views and the lobby's game setup began to carry step losses, to five when views and births began to carry service records, and to six when replay steps of every side began to carry every seat's report and battle views began to carry the steps that sub-units have lost, and to seven when the replay messages began to carry one timeline of turns and battle beats.</para>
    /// <para>Expected outcome: Seven.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Number = 7;

    /// <summary>The version of the game, without the commit suffix.</summary>
    /// <remarks>
    /// <para>Purpose: Two builds of one version compare as equal, whatever their commits.</para>
    /// <para>When to use: In the greeting and the sign-in request.</para>
    /// <para>Expected outcome: Such as <c>0.1.0-preview.1</c>, equal to the version in the Godot project.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string GameVersion { get; } = ReadVersion();

    /// <summary>Reads the version of this assembly.</summary>
    /// <remarks>
    /// <para>Purpose: Cuts the build metadata that follows a plus sign.</para>
    /// <para>When to use: Once, for <see cref="GameVersion"/>.</para>
    /// <para>Expected outcome: The version text, or <c>unknown</c> when the assembly has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string ReadVersion()
    {
        string? full = typeof(SignInProtocol).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrEmpty(full))
        {
            return "unknown";
        }

        int plus = full.IndexOf('+', StringComparison.Ordinal);
        return plus < 0 ? full : full[..plus];
    }
}
