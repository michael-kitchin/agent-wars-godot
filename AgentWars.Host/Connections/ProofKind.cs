namespace AgentWars.Host.Connections;

/// <summary>Whose proof it is, and of what.</summary>
/// <remarks>
/// <para>Purpose: Each kind has a label of its own that goes into the proof, so a proof of the client cannot be sent back as the host's, and a proof of the password cannot stand in for one of the token.</para>
/// <para>When to use: When a proof is made or checked.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ProofKind
{
    /// <summary>The client proves that it knows the password.</summary>
    ClientPassword,

    /// <summary>The host proves that it knows the password.</summary>
    HostPassword,

    /// <summary>The client proves that it holds the token.</summary>
    ClientToken,

    /// <summary>The host proves that it holds the token.</summary>
    HostToken,
}
