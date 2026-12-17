using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>seats</c> table.</summary>
/// <remarks>
/// <para>Purpose: Stores each seat's kind, home, doctrine, nickname, knockout and place. The model columns, counts and cost keep their defaults.</para>
/// <para>When to use: First in <see cref="MatchTables.All"/>, because later tables add to the seats it reads.</para>
/// <para>Expected outcome: One row for each seat, in seat order. <c>home_region</c> is the home's ID, looked up in <see cref="GameMap.Homes"/> on read.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a home that the map does not have.</para>
/// </remarks>
internal sealed class SeatsTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>seats</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "seats";

    /// <summary>Gets the statement that creates the table. The one change from the reference is <c>BETWEEN 1 AND 6</c>, because the port has up to six seats.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns and checks.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS seats (
          seat_id TEXT PRIMARY KEY,
          seat_order INTEGER NOT NULL UNIQUE CHECK (seat_order BETWEEN 1 AND 6),
          kind TEXT NOT NULL CHECK (kind IN ('human', 'ai')),
          home_region TEXT NOT NULL,
          nickname TEXT,
          model_id TEXT,
          reasoning_effort TEXT,
          provider_sort TEXT CHECK (provider_sort IN ('throughput', 'price', 'latency', 'nitro')),
          doctrine_choice TEXT CHECK (doctrine_choice IN ('aggressive', 'balanced', 'cautious', 'random')),
          doctrine TEXT CHECK (doctrine IN ('aggressive', 'balanced', 'cautious')),
          out_turn INTEGER,
          out_by TEXT,
          out_reasons TEXT NOT NULL DEFAULT '[]',
          place INTEGER,
          consultation_count INTEGER NOT NULL DEFAULT 0,
          cost_usd REAL NOT NULL DEFAULT 0,
          think_time_ms INTEGER NOT NULL DEFAULT 0,
          offers_battles INTEGER NOT NULL DEFAULT 1
        )
        """;

    /// <summary>Writes a row for each seat.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the seats.</para>
    /// <para>When to use: By <see cref="MatchTables.Replace"/>.</para>
    /// <para>Expected outcome: Rows in seat order.</para>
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
            "INSERT INTO seats (seat_id, seat_order, kind, home_region, nickname, doctrine_choice, doctrine, out_turn, out_by, out_reasons, place, offers_battles) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12)", 12);
        for (int index = 0; index < state.Seats.Length; index++)
        {
            MatchSeat seat = state.Seats[index];
            insert.Run(
                StoredText.Of(seat.Id), index + 1, StoredText.Of(seat.Kind), seat.Home.Id, seat.Nickname,
                seat.Doctrine is { } doctrine ? StoredText.Of(doctrine.Choice) : null,
                seat.Doctrine is { } chosen ? StoredText.Of(chosen.Doctrine) : null,
                seat.Knockout?.Turn, seat.Knockout?.By is { } by ? StoredText.Of(by) : null,
                StoredJson.Write(seat.Knockout?.Reasons ?? []), seat.Place, seat.OffersBattles ? 1 : 0);
        }
    }

    /// <summary>Reads the seats into the state.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds each seat's identity, with its side code numbered by kind.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with its seats.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(map);
        List<SeatRow> rows = reader.Query(
            "SELECT seat_id, kind, home_region, nickname, doctrine_choice, doctrine, out_turn, out_by, out_reasons, place, offers_battles FROM seats ORDER BY seat_order",
            row => new SeatRow(
                StoredText.ParseSeat(RowReader.Text(row, 0)), StoredText.ParseSeatKind(RowReader.Text(row, 1)), RowReader.Text(row, 2), RowReader.OptionalText(row, 3),
                RowReader.OptionalText(row, 4) is { } choice && RowReader.OptionalText(row, 5) is { } doctrine
                    ? new SeatDoctrine(StoredText.ParseDoctrineChoice(choice), StoredText.ParseDoctrine(doctrine)) : null,
                RowReader.OptionalInt(row, 6), RowReader.OptionalText(row, 7), RowReader.Text(row, 8), RowReader.OptionalInt(row, 9), row.GetInt32(10) != 0));
        ImmutableArray<SideCode> codes = SideCode.ForSeats([.. rows.Select(row => row.Kind)]);
        ImmutableArray<MatchSeat>.Builder seats = ImmutableArray.CreateBuilder<MatchSeat>(rows.Count);
        for (int index = 0; index < rows.Count; index++)
        {
            SeatRow row = rows[index];
            HomeRegion home = map.Homes.FirstOrDefault(candidate => string.Equals(candidate.Id, row.Home, StringComparison.Ordinal))
                ?? throw new MatchStorageException($"The match file names the home '{row.Home}', which the map does not have.");
            SeatKnockout? knockout = row.OutTurn is { } turn
                ? new SeatKnockout(turn, row.OutBy is { } by ? StoredText.ParseSeat(by) : null, StoredJson.Read<ImmutableArray<SeatOutReason>>(row.OutReasons))
                : null;
            seats.Add(new MatchSeat(row.Id, row.Kind, codes[index], home, row.Doctrine) { Nickname = row.Nickname, Knockout = knockout, Place = row.Place, OffersBattles = row.OffersBattles });
        }

        return state with { Seats = seats.MoveToImmutable() };
    }

    /// <summary>One row of the table.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the columns from the query to the seat.</para>
    /// <para>When to use: Inside <see cref="Read"/>.</para>
    /// <para>Expected outcome: A plain record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Id">The seat.</param>
    /// <param name="Kind">Human or AI.</param>
    /// <param name="Home">The home region's ID.</param>
    /// <param name="Nickname">The nickname.</param>
    /// <param name="Doctrine">The doctrine, if any.</param>
    /// <param name="OutTurn">The turn the seat was knocked out.</param>
    /// <param name="OutBy">The seat credited with the knockout.</param>
    /// <param name="OutReasons">The reasons as JSON.</param>
    /// <param name="Place">The final place.</param>
    private sealed record SeatRow(SeatId Id, SeatKind Kind, string Home, string? Nickname, SeatDoctrine? Doctrine, int? OutTurn, string? OutBy, string OutReasons, int? Place, bool OffersBattles);
}
