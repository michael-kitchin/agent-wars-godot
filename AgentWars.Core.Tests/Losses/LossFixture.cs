using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Losses;

/// <summary>Small builders for the loss tests.</summary>
/// <remarks>
/// <para>Purpose: Keeps IDs, hexes and units short in the tests.</para>
/// <para>When to use: In the unit test project.</para>
/// <para>Expected outcome: The tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LossFixture
{
    /// <summary>The first seat.</summary>
    /// <remarks>
    /// <para>Purpose: A fixed seat for the loss tests.</para>
    /// <para>When to use: By the loss tests.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static SeatId One { get; } = SeatId.TryParse("seat1") ?? throw new InvalidOperationException();

    /// <summary>The second seat.</summary>
    /// <remarks>
    /// <para>Purpose: A fixed seat for the loss tests.</para>
    /// <para>When to use: By the loss tests.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static SeatId Two { get; } = SeatId.TryParse("seat2") ?? throw new InvalidOperationException();

    /// <summary>Reads a unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the tests.</para>
    /// <para>When to use: By the loss tests.</para>
    /// <para>Expected outcome: The ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The ID text, such as a1-i1.</param>
    public static UnitId Id(string text) => UnitId.TryParse(text) ?? throw new InvalidOperationException(text);

    /// <summary>Reads a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the tests.</para>
    /// <para>When to use: By the loss tests.</para>
    /// <para>Expected outcome: The hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The H3 text.</param>
    public static HexCell Cell(string text) => HexCell.Parse(text);

    /// <summary>Makes a unit.</summary>
    /// <remarks>
    /// <para>Purpose: The loss tests only need the ID, owner and cell.</para>
    /// <para>When to use: By the loss tests.</para>
    /// <para>Expected outcome: A unit on plains with display order 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The ID.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="order">The display order.</param>
    public static MatchUnit Unit(UnitId id, Owner owner, HexCell cell, int order = 1) => new(id, owner, cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), order);
}
