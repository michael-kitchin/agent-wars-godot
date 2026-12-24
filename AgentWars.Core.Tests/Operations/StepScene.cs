using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Made-up hexes, units and facts for the step rules of operations.</summary>
/// <remarks>
/// <para>Purpose: Ports the fixtures of the reference's sea operation tests. Hexes and units are named by text such as <c>port</c> and <c>inf-a</c>, and each name keeps one real hex or one unit of the first AI seat. The prefix of a unit name gives its type, and the suffix its number or its letter.</para>
/// <para>When to use: In the tests of the operation steps.</para>
/// <para>Expected outcome: A scene holds the places and orders of one case.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class StepScene
{
    /// <summary>The name of the muster port.</summary>
    /// <remarks>
    /// <para>Purpose: The default muster of <see cref="Operation"/> and the default return port.</para>
    /// <para>When to use: Passed to <see cref="Hex"/> by name.</para>
    /// <para>Expected outcome: The text <c>port</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Port = "port";
    /// <summary>The name of the objective city.</summary>
    /// <remarks>
    /// <para>Purpose: The objective of <see cref="Operation"/>.</para>
    /// <para>When to use: Passed to <see cref="Hex"/> by name.</para>
    /// <para>Expected outcome: The text <c>city</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string City = "city";
    /// <summary>The name of the landing hex.</summary>
    /// <remarks>
    /// <para>Purpose: The default landing choice of the scene.</para>
    /// <para>When to use: Passed to <see cref="Hex"/> by name.</para>
    /// <para>Expected outcome: The text <c>beach</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Beach = "beach";

    /// <summary>The lock for the name tables.</summary>
    /// <remarks>
    /// <para>Purpose: Several tests share the static hex names, so access is locked.</para>
    /// <para>When to use: Held by <see cref="Hex"/> while it reads or fills them.</para>
    /// <para>Expected outcome: Serialized access to the hex names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly object Gate = new();
    /// <summary>The hex given to each name.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a name on one hex across every scene.</para>
    /// <para>When to use: Read and filled by <see cref="Hex"/> under the lock.</para>
    /// <para>Expected outcome: One entry for each name used so far.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<string, HexCell> Cells = [];
    /// <summary>The unused hexes around a fixed base cell, in sorted order.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each new name a real hex, and the same one on every run.</para>
    /// <para>When to use: Dequeued by <see cref="Hex"/> the first time a name appears.</para>
    /// <para>Expected outcome: The sorted hexes within eight rings of the base cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Queue<HexCell> Free = new(HexGrid.Disk(HexCell.Parse("831fa5fffffffff"), 8).Order());

    /// <summary>Where each unit stands.</summary>
    /// <remarks>
    /// <para>Purpose: The facts need a hex for each unit.</para>
    /// <para>When to use: Filled by <see cref="Place"/>.</para>
    /// <para>Expected outcome: One entry for each placed unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<UnitId, HexCell> _hex = [];
    /// <summary>Which carrier each cargo unit is aboard.</summary>
    /// <remarks>
    /// <para>Purpose: The facts need the carrier of loaded units.</para>
    /// <para>When to use: Filled by <see cref="Carry"/>.</para>
    /// <para>Expected outcome: One entry for each loaded unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<UnitId, UnitId> _carrier = [];
    /// <summary>The standing order of each unit.</summary>
    /// <remarks>
    /// <para>Purpose: The facts need the orders that units already hold.</para>
    /// <para>When to use: Filled by <see cref="Order"/>.</para>
    /// <para>Expected outcome: One entry for each unit with an order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<UnitId, StoredOrderFact> _orders = [];

    /// <summary>The turn of the facts.</summary>
    public int Turn { get; set; } = 1;

    /// <summary>Whether the objective is an enemy city.</summary>
    public bool ObjectiveIsEnemyCity { get; set; } = true;

    /// <summary>Whether the seat holds the objective.</summary>
    public bool ObjectiveIsOwn { get; set; }

    /// <summary>The landing choice.</summary>
    public Func<HexCell, HexCell?, HexCell?> ChooseLanding { get; set; } = (_, _) => Hex(Beach);

    /// <summary>The return port choice.</summary>
    public Func<HexCell, HexCell?> ChooseReturnPort { get; set; } = _ => Hex(Port);

    /// <summary>Whether cargo may unload on a hex.</summary>
    public Func<HexCell, bool> UnloadLegalAt { get; set; } = _ => false;

    /// <summary>Gives the hex of a name.</summary>
    /// <remarks>
    /// <para>Purpose: Each name keeps one hex.</para>
    /// <para>When to use: For every hex of a case.</para>
    /// <para>Expected outcome: The same hex for the same name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    public static HexCell Hex(string name)
    {
        lock (Gate)
        {
            if (!Cells.TryGetValue(name, out HexCell cell))
            {
                cell = Free.Dequeue();
                Cells[name] = cell;
            }

            return cell;
        }
    }

    /// <summary>Gives the unit of a name such as <c>inf-a</c>, <c>ship-1</c>, <c>arm-b</c> or <c>air-1</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The prefix gives the type and the suffix the ordinal, a letter counting from 1.</para>
    /// <para>When to use: For every unit of a case.</para>
    /// <para>Expected outcome: The same unit for the same name.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> for an unknown prefix.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    public static UnitId Unit(string name)
    {
        string[] parts = name.Split('-');
        UnitType type = parts[0] switch
        {
            "inf" => UnitType.Infantry,
            "arm" => UnitType.Armor,
            "ship" => UnitType.Naval,
            "air" => UnitType.Air,
            _ => throw new ArgumentException("Unknown unit name " + name, nameof(name)),
        };
        int ordinal = int.TryParse(parts[1], out int number) ? number : parts[1][0] - 'a' + 1;
        return new UnitId(new SideCode(SeatKind.Ai, 1), type, ordinal);
    }

    /// <summary>Makes the operation of the reference fixtures.</summary>
    /// <remarks>
    /// <para>Purpose: The sea defaults of the reference: objective city, muster port, launched and phase turn 1, engine source.</para>
    /// <para>When to use: For every case.</para>
    /// <para>Expected outcome: An operation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="phase">The phase.</param>
    /// <param name="units">The ground units.</param>
    /// <param name="carriers">The carriers.</param>
    /// <param name="method">The method.</param>
    public static Operation Operation(OperationPhase phase, string[] units, string[] carriers, OperationMethod method = OperationMethod.Sea) =>
        new()
        {
            Id = "seat-op1",
            Method = method,
            Objective = Hex(City),
            Muster = Hex(Port),
            Landing = null,
            Units = [.. units.Select(Unit)],
            Carriers = [.. carriers.Select(Unit)],
            Phase = phase,
            Source = OperationSource.Engine,
            LaunchedTurn = 1,
            PhaseTurn = 1,
        };

    /// <summary>Places units on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The <c>placed</c> helper of the reference.</para>
    /// <para>When to use: To set up a case.</para>
    /// <para>Expected outcome: The units stand on the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The hex name.</param>
    /// <param name="names">The unit names.</param>
    public StepScene Place(string hex, params string[] names)
    {
        foreach (string name in names)
        {
            _hex[Unit(name)] = Hex(hex);
        }

        return this;
    }

    /// <summary>Puts a unit aboard a carrier in the facts.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the carrier map.</para>
    /// <para>When to use: To set up a case.</para>
    /// <para>Expected outcome: The unit is aboard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cargo">The unit name.</param>
    /// <param name="carrier">The carrier name.</param>
    public StepScene Carry(string cargo, string carrier)
    {
        _carrier[Unit(cargo)] = Unit(carrier);
        return this;
    }

    /// <summary>Stores an order of a unit in the facts.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the stored order map.</para>
    /// <para>When to use: To set up a case.</para>
    /// <para>Expected outcome: The unit has the order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit name.</param>
    /// <param name="type">The order type.</param>
    /// <param name="hex">The hex name, or null.</param>
    public StepScene Order(string unit, StandingOrderType type, string? hex)
    {
        _orders[Unit(unit)] = new StoredOrderFact(type, hex is null ? null : Hex(hex));
        return this;
    }

    /// <summary>Moves a unit to another hex.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a case change one unit's place.</para>
    /// <para>When to use: To set up a case.</para>
    /// <para>Expected outcome: The unit is on the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The unit name.</param>
    /// <param name="hex">The hex name.</param>
    public StepScene Move(string name, string hex) => Place(hex, name);

    /// <summary>Builds the facts.</summary>
    /// <remarks>
    /// <para>Purpose: The facts of the reference fixture with this scene's places.</para>
    /// <para>When to use: At the step.</para>
    /// <para>Expected outcome: The facts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OperationFacts Facts() =>
        new() { TurnNumber = Turn, UnitHex = _hex.ToImmutableDictionary(), CarrierByCargo = _carrier.ToImmutableDictionary(), StoredOrders = _orders.ToImmutableDictionary(), ObjectiveIsEnemyCity = ObjectiveIsEnemyCity, ObjectiveIsOwn = ObjectiveIsOwn, ObjectiveHasEnemyUnit = false, ChooseLanding = ChooseLanding, ChooseReturnPort = ChooseReturnPort, UnloadLegalAt = UnloadLegalAt };

    /// <summary>Lists the actions as short text.</summary>
    /// <remarks>
    /// <para>Purpose: Lets an assertion compare kinds and units.</para>
    /// <para>When to use: In assertions.</para>
    /// <para>Expected outcome: Text such as <c>CancelOrder:ai1-I1</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="actions">The actions.</param>
    public static string[] Kinds(IEnumerable<OperationAction> actions) => [.. actions.Select(action => $"{action.Kind}:{action.Unit}")];
}
