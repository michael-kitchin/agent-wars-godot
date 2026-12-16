using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Playback;

/// <summary>Units that glide or fade together, drawn as one coin.</summary>
/// <remarks>
/// <para>Purpose: Another side's cargo travels as a second mover on exactly its carrier's path. Drawn alone, the two would be two coins in one place, so movers that share a path and a moment are drawn as one pile.</para>
/// <para>When to use: Read from <see cref="MoverGroups.Of"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Pile">The units in the group, ordered like a pile. Its hex is where the first unit started.</param>
/// <param name="Path">The hexes to travel along. One hex means the group stands in place and fades.</param>
/// <param name="Along">How far along the path it is, from 0 to 1, with equal time for every step.</param>
/// <param name="Opacity">1 for a solid coin, less while it fades in or out.</param>
public sealed record MoverGroup(UnitPile Pile, ImmutableArray<HexCell> Path, double Along, double Opacity)
{
    /// <summary>Tells whether the group flies along its path.</summary>
    /// <remarks>
    /// <para>Purpose: A flying group's coin follows the arc of its flight line.</para>
    /// <para>When to use: Read by the unit layer when it places a mover.</para>
    /// <para>Expected outcome: The flag of the group's units, which share a flight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Flies { get; init; }

    /// <summary>Gives the leg of the path that the group is on.</summary>
    /// <remarks>
    /// <para>Purpose: A coin is drawn between two hex centers, so the layer needs the two hexes and how far along the leg it is.</para>
    /// <para>When to use: Every frame, for each moving coin.</para>
    /// <para>Expected outcome: The same hex twice, with fraction 0, for a coin that does not glide.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (HexCell From, HexCell To, double Fraction) Leg
    {
        get
        {
            if (Path.Length < 2)
            {
                return (Pile.Cell, Pile.Cell, 0.0);
            }

            double steps = Path.Length - 1;
            double position = Math.Clamp(Along, 0.0, 1.0) * steps;
            int index = Math.Min((int)Math.Floor(position), Path.Length - 2);
            return (Path[index], Path[index + 1], position - index);
        }
    }
}
