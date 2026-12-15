

namespace AgentWars.Presentation.Lines;

/// <summary>One level of detail of a border group.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a level: the zoom band it serves and its cells of parts.</para>
/// <para>When to use: Only through <see cref="VectorPackReader"/>.</para>
/// <para>Expected outcome: The fields as stored.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MinZoom">The first zoom the level serves.</param>
/// <param name="MaxZoom">The zoom the level stops before, or null when it has no end.</param>
/// <param name="CellDeg">The size of a cell in degrees.</param>
/// <param name="Cells">The parts of each cell, by the cell's key. A part is a first latitude and longitude and then the steps from each point to the next, in stored units.</param>
public sealed record BorderLodJson(double MinZoom, double? MaxZoom, double CellDeg, Dictionary<string, List<List<long>>> Cells);
