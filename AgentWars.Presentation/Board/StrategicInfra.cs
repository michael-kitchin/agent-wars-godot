using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Board;

/// <summary>The airport and seaport glyphs of one strategic hex.</summary>
/// <remarks>
/// <para>Purpose: The normal view draws one airplane when the hex has any airport and one anchor when it has any seaport. It never shows counts or cities.</para>
/// <para>When to use: Returned by <see cref="InfraMarks.Strategic"/>.</para>
/// <para>Expected outcome: At least one of the two flags is true.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Airport">Whether the hex has an airport.</param>
/// <param name="Seaport">Whether the hex has a seaport.</param>
public readonly record struct StrategicInfra(HexCell Cell, bool Airport, bool Seaport);
