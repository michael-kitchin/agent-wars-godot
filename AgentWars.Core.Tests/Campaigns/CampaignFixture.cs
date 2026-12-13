using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Campaigns;

/// <summary>A made-up grid of hexes with names such as <c>5:0</c>, and made-up units, for the campaign rule tests.</summary>
/// <remarks>
/// <para>Purpose: The reference tests name hexes by their grid position and measure hops as the larger coordinate difference. This gives real hexes those names, and the same hops.</para>
/// <para>When to use: In the campaign rule tests that do not read an exported situation.</para>
/// <para>Expected outcome: Each name keeps one hex. Units are named by the letter and number the test gives.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CampaignFixture
{
    private readonly Dictionary<string, HexCell> _cells = [];
    private readonly Dictionary<HexCell, string> _names = [];
    private readonly Queue<HexCell> _free = new(HexGrid.Disk(HexCell.TryParse("831fa5fffffffff") ?? throw new InvalidOperationException("Bad base cell."), 8).Order());
    private readonly Dictionary<string, UnitId> _units = [];

    /// <summary>The hop measure of the reference tests.</summary>
    /// <remarks>
    /// <para>Purpose: The larger of the two coordinate differences between the names.</para>
    /// <para>When to use: Pass it to the campaign rules.</para>
    /// <para>Expected outcome: The hops between two hexes made by <see cref="Cell"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HopDistance Hops => (from, to) =>
    {
        (int ax, int ay) = Parse(_names[from]);
        (int bx, int by) = Parse(_names[to]);
        return Math.Max(Math.Abs(ax - bx), Math.Abs(ay - by));
    };

    /// <summary>Gives the hex of a name.</summary>
    /// <remarks>
    /// <para>Purpose: The first use of a name picks the next free hex.</para>
    /// <para>When to use: For every hex of a test.</para>
    /// <para>Expected outcome: The same hex for the same name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    public HexCell Cell(string name)
    {
        if (!_cells.TryGetValue(name, out HexCell cell))
        {
            cell = _free.Dequeue();
            _cells[name] = cell;
            _names[cell] = name;
        }

        return cell;
    }

    /// <summary>Gives the hexes of some names.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a loop in the tests.</para>
    /// <para>When to use: For lists of hexes.</para>
    /// <para>Expected outcome: One hex for each name, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="names">The names.</param>
    public HexCell[] Cells(params string[] names) => [.. names.Select(Cell)];

    /// <summary>Gives the name of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test compare results as text.</para>
    /// <para>When to use: When an assertion lists hexes.</para>
    /// <para>Expected outcome: The name given to <see cref="Cell"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public string Name(HexCell cell) => _names[cell];

    /// <summary>Gives the unit of a name.</summary>
    /// <remarks>
    /// <para>Purpose: Each name keeps one infantry unit ID of the first AI side. Units are numbered in the order they are first named, so they sort in that order.</para>
    /// <para>When to use: For every unit of a test.</para>
    /// <para>Expected outcome: The same unit for the same name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    public UnitId Unit(string name)
    {
        if (!_units.TryGetValue(name, out UnitId unit))
        {
            unit = new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Infantry, _units.Count + 1);
            _units[name] = unit;
        }

        return unit;
    }

    /// <summary>Gives the name of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test compare results as text.</para>
    /// <para>When to use: When an assertion lists units.</para>
    /// <para>Expected outcome: The name given to <see cref="Unit"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public string UnitName(UnitId unit) => _units.First(pair => pair.Value == unit).Key;

    /// <summary>Makes a campaign unit.</summary>
    /// <remarks>
    /// <para>Purpose: A named unit on a named hex.</para>
    /// <para>When to use: For the ground units of a test.</para>
    /// <para>Expected outcome: A unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit's name.</param>
    /// <param name="cell">The hex's name.</param>
    public CampaignUnit At(string unit, string cell) => new(Unit(unit), Cell(cell));

    /// <summary>Makes an enemy city of the second seat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference tests' city helper.</para>
    /// <para>When to use: For the candidate cities of a test.</para>
    /// <para>Expected outcome: A city whose home side holds it when it is in the enemy home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The hex's name.</param>
    /// <param name="urban">How many city cells it has.</param>
    /// <param name="inEnemyHome">Whether it lies in the enemy's home.</param>
    /// <param name="fortified">How many fortified cells are known.</param>
    public CampaignCity City(string name, int urban, bool inEnemyHome = false, int fortified = 0) =>
        new(Cell(name), urban, new SeatId(2), inEnemyHome, inEnemyHome, false, fortified, false);

    /// <summary>Makes a map of steps.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the step maps of the tests in one line.</para>
    /// <para>When to use: For land and sea steps.</para>
    /// <para>Expected outcome: A map from hex to steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="steps">The names and their steps.</param>
    public Dictionary<HexCell, int> Steps(params (string Name, int Steps)[] steps) => steps.ToDictionary(pair => Cell(pair.Name), pair => pair.Steps);

    private static (int X, int Y) Parse(string name)
    {
        string[] parts = name.Split(':');
        return (int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture), int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture));
    }
}
