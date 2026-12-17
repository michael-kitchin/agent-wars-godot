using System.Reflection;

namespace AgentWars.Godot;

/// <summary>Reads the client's version.</summary>
/// <remarks>
/// <para>Purpose: One place reads the assembly's informational version, for the title screen, the log header and the About tab.</para>
/// <para>When to use: Pass <see cref="Informational"/> to <c>BuildVersion.Of</c>.</para>
/// <para>Expected outcome: The attribute's text, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ClientVersion
{
    /// <summary>The client's informational version, such as <c>0.1.0-preview.1+abc</c>, or null.</summary>
    public static string? Informational { get; } = typeof(ClientVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
}
