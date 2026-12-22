using AgentWars.Host.Commanders;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Hosting;

/// <summary>What the hosted game gives every match that it builds.</summary>
/// <remarks>
/// <para>Purpose: Keeps the arguments of <see cref="MatchBuilder"/> in one value, because the same register, clock and way back serve every match of a run.</para>
/// <para>When to use: Made once by the hosted game.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Players">The players of the run, which the session shares with the gate.</param>
/// <param name="News">What the host player's own client reads about the commanders.</param>
/// <param name="Time">The clock of every limit.</param>
/// <param name="Dedicated">Whether the host plays no seat itself.</param>
/// <param name="Handback">Takes the connections when the match ends by its own rules.</param>
/// <param name="StopReason">What the goodbye says when the match is stopped before its end.</param>
internal sealed record MatchParts(PlayerRegister Players, CommanderNews News, TimeProvider Time, bool Dedicated, Func<IReadOnlyList<ClientConnection>, Task> Handback, GoodbyeReason StopReason);
