using AgentWars.Core.Geometry;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Playback;

/// <summary>A line that grows between two hexes.</summary>
/// <remarks>
/// <para>Purpose: A flight, a shot or a launch, drawn from its origin toward its target.</para>
/// <para>When to use: Read from <see cref="PlaybackMoment.Lines"/>. A row with no known origin never becomes a line.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">What the line shows.</param>
/// <param name="Owner">Whose line it is, or null when the row does not say.</param>
/// <param name="From">The hex it starts in.</param>
/// <param name="To">The hex it ends in.</param>
/// <param name="Progress">How far it has grown, from 0 to 1.</param>
/// <param name="Dashed">Whether it is drawn dashed, which a shot of air units is.</param>
public sealed record PlaybackLine(PlaybackLineKind Kind, Owner? Owner, HexCell From, HexCell To, double Progress, bool Dashed);
