namespace AgentWars.Presentation.Diagnostics;

/// <summary>Reads the build's version from its informational version text.</summary>
/// <remarks>
/// <para>Purpose: One rule for the version that the title screen, the log header and the About tab show.</para>
/// <para>When to use: With the assembly's informational version.</para>
/// <para>Expected outcome: The version without the build metadata, or null for a build that has none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BuildVersion
{
    /// <summary>The version that the build tools give a project that sets none.</summary>
    private const string DefaultVersion = "1.0.0";

    /// <summary>Cuts the version out of the informational version.</summary>
    /// <remarks>
    /// <para>Purpose: The text before a plus sign is the version. Nothing, or the build tools' default, means no version.</para>
    /// <para>When to use: When a screen or the log names the version.</para>
    /// <para>Expected outcome: For example <c>0.1.0-preview.1</c>, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="informationalVersion">The assembly's informational version, or null.</param>
    /// <returns>The version, or null when the build has none.</returns>
    public static string? Of(string? informationalVersion)
    {
        string version = (informationalVersion ?? string.Empty).Split('+')[0].Trim();
        bool none = version.Length == 0 || string.Equals(version, DefaultVersion, StringComparison.Ordinal);
        return none ? null : version;
    }
}
