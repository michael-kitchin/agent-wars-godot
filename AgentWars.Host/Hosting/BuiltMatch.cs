using AgentWars.Core.Storage;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Hosting;

/// <summary>A match that has been built and not yet started.</summary>
/// <remarks>
/// <para>Purpose: Holds the session and the match file together, so that a start that fails later can close the file again.</para>
/// <para>When to use: Returned by <see cref="MatchBuilder.BuildAsync"/>.</para>
/// <para>Expected outcome: Whoever holds it closes the file.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Session">The session. Nothing has run yet.</param>
/// <param name="Database">The match file. The session writes to it.</param>
internal sealed record BuiltMatch(HostSession Session, MatchDatabase Database);
