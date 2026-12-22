namespace AgentWars.Host.Protocol;

/// <summary>The one warning about what the encrypted connection does not do.</summary>
/// <remarks>
/// <para>Purpose: Keeps the wording in one place. The console prints it, and the client hands it to its screens as a string, because the presentation project cannot see this one.</para>
/// <para>When to use: On the host's and the join screen, and in the console when a host opens its door.</para>
/// <para>Expected outcome: The same text everywhere.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ConnectionWarning
{
    /// <summary>The warning.</summary>
    /// <remarks>
    /// <para>Purpose: Says what the encryption gives and what it does not.</para>
    /// <para>When to use: Shown as it is.</para>
    /// <para>Expected outcome: Three sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Text = "The connection is encrypted. Without a password, anyone who can reach this computer can join, and nobody can check that they reached the right host. Use a long password that you use nowhere else.";
}
