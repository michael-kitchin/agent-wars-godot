using System.Collections.Immutable;
using System.Text.Json.Serialization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>standing_orders</c> table.</summary>
/// <remarks>
/// <para>Purpose: Stores each unit's standing order. <c>player_id</c> is the owner. <c>params</c> is JSON with the reference's keys where the meaning matches (<c>defendHex</c> for the target of a defend order, <c>destination</c> for that of any other type, <c>targetUnitId</c>, <c>maxDistance</c>, <c>avoidEnemies</c>, <c>engageEnRoute</c>, <c>waypoints</c>) and a new <c>waypointIndex</c>. <c>computed_route</c> has <c>turnsRemaining</c>, <c>nextMoveHex</c> and a new <c>turnEnds</c>. Hexes are H3 text here, and not the reference's number pairs.</para>
/// <para>When to use: In <see cref="MatchTables.All"/>.</para>
/// <para>Expected outcome: One row for each order.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for unreadable JSON.</para>
/// </remarks>
internal sealed class StandingOrdersTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>standing_orders</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "standing_orders";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS standing_orders (
          player_id TEXT NOT NULL,
          unit_id TEXT NOT NULL,
          order_type TEXT NOT NULL,
          params TEXT NOT NULL,
          computed_route TEXT,
          status TEXT NOT NULL,
          created_turn INTEGER NOT NULL,
          origin_hex TEXT NOT NULL,
          PRIMARY KEY (player_id, unit_id)
        )
        """;

    /// <summary>Writes a row for each order.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the orders.</para>
    /// <para>When to use: By <see cref="MatchTables.Replace"/>.</para>
    /// <para>Expected outcome: One row for each order.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The database refused a row.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert(
            "INSERT INTO standing_orders (player_id, unit_id, order_type, params, computed_route, status, created_turn, origin_hex) VALUES ($1, $2, $3, $4, $5, $6, $7, $8)", 8);
        foreach (StandingOrder order in state.StandingOrders.Values)
        {
            bool defends = order.Type == StandingOrderType.Defend;
            var parameters = new Parameters
            {
                DefendHex = defends ? order.Target : null,
                Destination = defends ? null : order.Target,
                TargetUnitId = order.TargetUnit,
                MaxDistance = order.MaxDistance,
                AvoidEnemies = order.AvoidsEnemies,
                EngageEnRoute = order.EngagesEnRoute,
                Waypoints = order.Waypoints.IsDefault ? [] : order.Waypoints,
                WaypointIndex = order.WaypointIndex,
            };
            var route = new Route { TurnsRemaining = order.TurnsRemaining, NextMoveHex = order.NextMove, TurnEnds = order.TurnEnds.IsDefault ? [] : order.TurnEnds, RouteSegments = order.RouteSegments.IsDefault ? [] : order.RouteSegments };
            insert.Run(
                StoredText.Of(order.Owner), StoredText.Of(order.Unit), StoredText.Of(order.Type), StoredJson.Write(parameters), StoredJson.Write(route),
                StoredText.Of(order.Status), order.CreatedTurn, StoredText.Of(order.Origin));
        }
    }

    /// <summary>Reads the orders into the state.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds <see cref="MatchState.StandingOrders"/>.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with its orders.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        List<StandingOrder> orders = reader.Query(
            "SELECT player_id, unit_id, order_type, params, computed_route, status, created_turn, origin_hex FROM standing_orders",
            row =>
            {
                Parameters parameters = StoredJson.Read<Parameters>(RowReader.Text(row, 3));
                Route route = StoredJson.Read<Route>(RowReader.OptionalText(row, 4) ?? throw new MatchStorageException("A standing order has no route."));
                return new StandingOrder
                {
                    Unit = StoredText.ParseUnit(RowReader.Text(row, 1)),
                    Owner = StoredText.ParseOwner(RowReader.Text(row, 0)),
                    Type = StoredText.ParseOrderType(RowReader.Text(row, 2)),
                    Status = StoredText.ParseOrderStatus(RowReader.Text(row, 5)),
                    Origin = StoredText.ParseCell(RowReader.Text(row, 7)),
                    CreatedTurn = row.GetInt32(6),
                    Target = parameters.DefendHex ?? parameters.Destination,
                    TargetUnit = parameters.TargetUnitId,
                    MaxDistance = parameters.MaxDistance,
                    AvoidsEnemies = parameters.AvoidEnemies,
                    EngagesEnRoute = parameters.EngageEnRoute,
                    Waypoints = parameters.Waypoints,
                    WaypointIndex = parameters.WaypointIndex,
                    TurnEnds = route.TurnEnds,
                    RouteSegments = route.RouteSegments.IsDefault ? [] : route.RouteSegments,
                    TurnsRemaining = route.TurnsRemaining,
                    NextMove = route.NextMoveHex,
                };
            });
        return state with { StandingOrders = orders.ToImmutableSortedDictionary(order => order.Unit, order => order) };
    }

    /// <summary>The <c>params</c> JSON of an order.</summary>
    /// <remarks>
    /// <para>Purpose: Freezes the names of the keys. A key with no value is left out.</para>
    /// <para>When to use: By the table's write and read.</para>
    /// <para>Expected outcome: The reference's key names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Parameters
    {
        /// <summary>Gets the post of a defend order.</summary>
        /// <remarks>
        /// <para>Purpose: The target of a defend order.</para>
        /// <para>When to use: In the JSON.</para>
        /// <para>Expected outcome: A hex or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("defendHex")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public HexCell? DefendHex { get; init; }

        /// <summary>Gets the destination of any other order.</summary>
        /// <remarks>
        /// <para>Purpose: The target of an order that is not a defend order.</para>
        /// <para>When to use: In the JSON.</para>
        /// <para>Expected outcome: A hex or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("destination")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public HexCell? Destination { get; init; }

        /// <summary>Gets the unit that a pursue order follows.</summary>
        /// <remarks>
        /// <para>Purpose: The target unit.</para>
        /// <para>When to use: In the JSON.</para>
        /// <para>Expected outcome: A unit ID or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("targetUnitId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public UnitId? TargetUnitId { get; init; }

        /// <summary>Gets the greatest distance a unit may stray.</summary>
        /// <remarks>
        /// <para>Purpose: The reach of the order.</para>
        /// <para>When to use: In the JSON.</para>
        /// <para>Expected outcome: A number or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("maxDistance")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? MaxDistance { get; init; }

        /// <summary>Gets whether the route keeps clear of enemies.</summary>
        /// <remarks>
        /// <para>Purpose: The route choice.</para>
        /// <para>When to use: In the JSON.</para>
        /// <para>Expected outcome: A flag.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("avoidEnemies")]
        public bool AvoidEnemies { get; init; }

        /// <summary>Gets whether a march fires at enemies on its way.</summary>
        /// <remarks>
        /// <para>Purpose: The fire choice of a march.</para>
        /// <para>When to use: In the JSON.</para>
        /// <para>Expected outcome: A flag.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("engageEnRoute")]
        public bool EngageEnRoute { get; init; }

        /// <summary>Gets the patrol waypoints.</summary>
        /// <remarks>
        /// <para>Purpose: The patrol route.</para>
        /// <para>When to use: In the JSON.</para>
        /// <para>Expected outcome: A list of hexes.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("waypoints")]
        public ImmutableArray<HexCell> Waypoints { get; init; } = [];

        /// <summary>Gets the waypoint the unit is heading for. The reference has no such key.</summary>
        /// <remarks>
        /// <para>Purpose: Resumes a patrol where it was.</para>
        /// <para>When to use: In the JSON.</para>
        /// <para>Expected outcome: A number.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("waypointIndex")]
        public int WaypointIndex { get; init; }
    }

    /// <summary>The <c>computed_route</c> JSON of an order.</summary>
    /// <remarks>
    /// <para>Purpose: Freezes the names of the keys.</para>
    /// <para>When to use: By the table's write and read.</para>
    /// <para>Expected outcome: The reference's key names and a new <c>turnEnds</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Route
    {
        /// <summary>Gets the turns left on the route.</summary>
        /// <remarks>
        /// <para>Purpose: The length of the route.</para>
        /// <para>When to use: In the JSON.</para>
        /// <para>Expected outcome: A number.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("turnsRemaining")]
        public int TurnsRemaining { get; init; }

        /// <summary>Gets the next hex of the route.</summary>
        /// <remarks>
        /// <para>Purpose: Where the unit goes next.</para>
        /// <para>When to use: In the JSON.</para>
        /// <para>Expected outcome: A hex or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("nextMoveHex")]
        public HexCell? NextMoveHex { get; init; }

        /// <summary>Gets where each turn of the route ends. The reference has no such key.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps the route in turns.</para>
        /// <para>When to use: In the JSON.</para>
        /// <para>Expected outcome: A list of hexes.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("turnEnds")]
        public ImmutableArray<HexCell> TurnEnds { get; init; } = [];

        /// <summary>Gets the cells of each turn of the route. The reference caches the same lists.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps the whole route for the commander's tool that lists orders.</para>
        /// <para>When to use: In the JSON.</para>
        /// <para>Expected outcome: A list of lists of hexes.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("routeSegments")]
        public ImmutableArray<ImmutableArray<HexCell>> RouteSegments { get; init; } = [];
    }
}
