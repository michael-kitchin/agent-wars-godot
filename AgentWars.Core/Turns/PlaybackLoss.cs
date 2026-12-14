using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>One unit lost during a turn that a seat may watch.</summary>
/// <remarks>
/// <para>Purpose: Marks where and when the unit left the map.</para>
/// <para>When to use: In <see cref="TurnPlayback.Losses"/>.</para>
/// <para>Expected outcome: An immutable value, taken from the seat's combat report so the two agree.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Stage">The stage that ended with the loss.</param>
/// <param name="Unit">The lost unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="Cell">The hex where it was lost.</param>
public sealed record PlaybackLoss(PlaybackStage Stage, UnitId Unit, Owner Owner, HexCell Cell);
