using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Board;

/// <summary>What lies on the ground of one hex besides its terrain.</summary>
/// <remarks>
/// <para>Purpose: Gives the map's layers the counts of cities, airports and seaports now and at the start, and the fortification level.</para>
/// <para>When to use: Read from <see cref="MapBoard.Marks"/>. Only hexes that have a mark are listed.</para>
/// <para>Expected outcome: Immutable facts. The walls take the controller's color.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Start">The counts that the map prints.</param>
/// <param name="Now">The counts the viewer knows now, which differ after damage.</param>
/// <param name="Fortified">How many of the hex's tactical cells are fortified.</param>
/// <param name="FortificationLevel">The fortification level, from 0 to 4.</param>
/// <param name="WallColor">The map color of the hex's controller, or gray when the viewer does not know one.</param>
public sealed record HexMarks(HexCell Cell, HexInfrastructure Start, HexInfrastructure Now, int Fortified, int FortificationLevel, RgbColor WallColor)
{
    /// <summary>Whether rubble lies on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: A hex that lost cities, airports or seaports shows rubble.</para>
    /// <para>When to use: When the mark layer decides what to draw.</para>
    /// <para>Expected outcome: True when any count is below its starting value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasRubble => Now.UrbanCells < Start.UrbanCells || Now.Airports < Start.Airports || Now.Seaports < Start.Seaports;
}
