using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>seats</c> table.</summary>
/// <remarks>
/// <para>Purpose: Stores each seat's kind, side code, home, doctrine, nickname, knockout and place, the model settings and tally of its commander, and whether a person held it before.</para>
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
          side_code TEXT NOT NULL,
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
          offers_battles INTEGER NOT NULL DEFAULT 1,
          was_human INTEGER NOT NULL DEFAULT 0 CHECK (was_human IN (0, 1)),
          former_nickname TEXT,
          stand_in INTEGER NOT NULL DEFAULT 0 CHECK (stand_in IN (0, 1))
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
            "INSERT INTO seats (seat_id, seat_order, side_code, kind, home_region, nickname, model_id, reasoning_effort, provider_sort, doctrine_choice, doctrine, out_turn, out_by, out_reasons, place, "
            + "consultation_count, cost_usd, think_time_ms, offers_battles, was_human, former_nickname, stand_in) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16, $17, $18, $19, $20, $21, $22)", 22);
        for (int index = 0; index < state.Seats.Length; index++)
        {
            MatchSeat seat = state.Seats[index];
            insert.Run(
                StoredText.Of(seat.Id), index + 1, seat.Code.ToString(), StoredText.Of(seat.Kind), seat.Home.Id, seat.Nickname,
                seat.Commander?.ModelId, seat.Commander?.Effort, seat.Commander is { } commander ? ProviderSortText(commander.Sort) : null,
                seat.Doctrine is { } doctrine ? StoredText.Of(doctrine.Choice) : null,
                seat.Doctrine is { } chosen ? StoredText.Of(chosen.Doctrine) : null,
                seat.Knockout?.Turn, seat.Knockout?.By is { } by ? StoredText.Of(by) : null,
                StoredJson.Write(seat.Knockout?.Reasons ?? []), seat.Place,
                seat.Tally.Consultations, seat.Tally.CostUsd, (long)seat.Tally.ThinkTime.TotalMilliseconds,
                seat.OffersBattles ? 1 : 0, seat.FormerPlayer is null ? 0 : 1, seat.FormerPlayer?.Nickname, seat.IsStandIn ? 1 : 0);
        }
    }

    /// <summary>Reads the seats into the state.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds each seat's identity, with the side code that the file holds.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with its seats.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read, or a side code is missing, wrong or used twice.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(map);
        List<SeatRow> rows = reader.Query(
            "SELECT seat_id, kind, home_region, nickname, doctrine_choice, doctrine, out_turn, out_by, out_reasons, place, offers_battles, side_code, model_id, reasoning_effort, provider_sort, "
            + "consultation_count, cost_usd, think_time_ms, was_human, former_nickname, stand_in FROM seats ORDER BY seat_order",
            row => new SeatRow
            {
                Id = StoredText.ParseSeat(RowReader.Text(row, 0)),
                Kind = StoredText.ParseSeatKind(RowReader.Text(row, 1)),
                Home = RowReader.Text(row, 2),
                Nickname = RowReader.OptionalText(row, 3),
                Doctrine = RowReader.OptionalText(row, 4) is { } choice && RowReader.OptionalText(row, 5) is { } doctrine
                    ? new SeatDoctrine(StoredText.ParseDoctrineChoice(choice), StoredText.ParseDoctrine(doctrine)) : null,
                OutTurn = RowReader.OptionalInt(row, 6),
                OutBy = RowReader.OptionalText(row, 7),
                OutReasons = RowReader.Text(row, 8),
                Place = RowReader.OptionalInt(row, 9),
                OffersBattles = row.GetInt32(10) != 0,
                Code = RowReader.Text(row, 11),
                Commander = RowReader.OptionalText(row, 12) is { } model || RowReader.OptionalText(row, 13) is not null || RowReader.OptionalText(row, 14) is not null
                    ? new SeatCommander(RowReader.OptionalText(row, 12), RowReader.OptionalText(row, 13), ParseProviderSort(RowReader.OptionalText(row, 14))) : null,
                Tally = new CommanderTally(row.GetDouble(16), row.GetInt32(15), TimeSpan.FromMilliseconds(row.GetInt64(17))),
                WasHuman = row.GetInt32(18) != 0,
                FormerNickname = RowReader.OptionalText(row, 19),
                StandIn = row.GetInt32(20) != 0,
            });
        ImmutableArray<MatchSeat>.Builder seats = ImmutableArray.CreateBuilder<MatchSeat>(rows.Count);
        HashSet<SideCode> used = [];
        foreach (SeatRow row in rows)
        {
            if (!SideCode.TryParse(row.Code, out SideCode code) || !used.Add(code))
            {
                throw new MatchStorageException("The match file holds a side code that is missing, wrong or used twice.");
            }

            if (row.WasHuman && row.Kind != SeatKind.Ai)
            {
                throw new MatchStorageException("The match file says that a person held a seat that is not an AI seat.");
            }

            if (row.StandIn && row.Kind != SeatKind.Ai)
            {
                throw new MatchStorageException("The match file says that the stand-in plays a seat that is not an AI seat.");
            }

            HomeRegion home = map.Homes.FirstOrDefault(candidate => string.Equals(candidate.Id, row.Home, StringComparison.Ordinal))
                ?? throw new MatchStorageException($"The match file names the home '{row.Home}', which the map does not have.");
            SeatKnockout? knockout = row.OutTurn is { } turn
                ? new SeatKnockout(turn, row.OutBy is { } by ? StoredText.ParseSeat(by) : null, StoredJson.Read<ImmutableArray<SeatOutReason>>(row.OutReasons))
                : null;
            seats.Add(new MatchSeat(row.Id, row.Kind, code, home, row.Doctrine)
            {
                Nickname = row.Nickname,
                Knockout = knockout,
                Place = row.Place,
                OffersBattles = row.OffersBattles,
                Commander = row.Commander,
                Tally = row.Tally,
                FormerPlayer = row.WasHuman ? new FormerPlayer(row.FormerNickname) : null,
                IsStandIn = row.StandIn,
            });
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
    private sealed record SeatRow
    {
        /// <summary>The seat that the row stores.</summary>
        /// <remarks>
        /// <para>Purpose: Names the seat that the rebuilt <see cref="MatchSeat"/> belongs to.</para>
        /// <para>When to use: Set from the <c>seat_id</c> column by the query in <see cref="SeatsTable.Read"/>, which then reads it to build the <see cref="MatchSeat"/>.</para>
        /// <para>Expected outcome: A seat ID; the rows come in seat order.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required SeatId Id { get; init; }

        /// <summary>Whether a person or an AI commander plays the seat.</summary>
        /// <remarks>
        /// <para>Purpose: Gives the seat its kind and lets the read refuse a former-player or stand-in flag on a seat that is not an AI seat.</para>
        /// <para>When to use: Set from the <c>kind</c> column by the query in <see cref="SeatsTable.Read"/>, which then reads it to build the <see cref="MatchSeat"/>.</para>
        /// <para>Expected outcome: <see cref="SeatKind.Human"/> or <see cref="SeatKind.Ai"/>.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required SeatKind Kind { get; init; }

        /// <summary>The ID of the seat's home region.</summary>
        /// <remarks>
        /// <para>Purpose: Is looked up in <see cref="GameMap.Homes"/> to find the home of the seat.</para>
        /// <para>When to use: Set from the <c>home_region</c> column by the query in <see cref="SeatsTable.Read"/>, which then reads it to build the <see cref="MatchSeat"/>.</para>
        /// <para>Expected outcome: A home ID of the loaded map; one that the map does not have makes the read throw <see cref="MatchStorageException"/>.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required string Home { get; init; }

        /// <summary>The nickname of the seat.</summary>
        /// <remarks>
        /// <para>Purpose: Restores the name that the players see for the seat.</para>
        /// <para>When to use: Set from the <c>nickname</c> column by the query in <see cref="SeatsTable.Read"/>, which then reads it to build the <see cref="MatchSeat"/>.</para>
        /// <para>Expected outcome: Null when the seat has no nickname.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required string? Nickname { get; init; }

        /// <summary>The seat's doctrine choice and the doctrine it resolved to.</summary>
        /// <remarks>
        /// <para>Purpose: Restores the doctrine that shapes an AI commander's coaching.</para>
        /// <para>When to use: Set by the query in <see cref="SeatsTable.Read"/> from the <c>doctrine_choice</c> and <c>doctrine</c> columns, which then reads it to build the <see cref="MatchSeat"/>.</para>
        /// <para>Expected outcome: Null unless both columns hold a value.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required SeatDoctrine? Doctrine { get; init; }

        /// <summary>The turn on which the seat was knocked out.</summary>
        /// <remarks>
        /// <para>Purpose: Decides whether the rebuilt seat gets a <see cref="SeatKnockout"/>.</para>
        /// <para>When to use: Set from the <c>out_turn</c> column by the query in <see cref="SeatsTable.Read"/>, which then reads it to build the <see cref="MatchSeat"/>.</para>
        /// <para>Expected outcome: Null for a seat that is still in the match.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required int? OutTurn { get; init; }

        /// <summary>The ID of the seat credited with the knockout, as stored text.</summary>
        /// <remarks>
        /// <para>Purpose: Restores who knocked the seat out.</para>
        /// <para>When to use: Set from the <c>out_by</c> column by the query in <see cref="SeatsTable.Read"/>, which then reads it to build the <see cref="MatchSeat"/>.</para>
        /// <para>Expected outcome: Null when no seat was credited or the seat is still in the match; read only when <see cref="OutTurn"/> is set.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required string? OutBy { get; init; }

        /// <summary>The reasons for the knockout, as JSON text.</summary>
        /// <remarks>
        /// <para>Purpose: Restores why the seat was knocked out.</para>
        /// <para>When to use: Set from the <c>out_reasons</c> column by the query in <see cref="SeatsTable.Read"/>, which then reads it to build the <see cref="MatchSeat"/>.</para>
        /// <para>Expected outcome: A JSON array of <see cref="SeatOutReason"/> values; <c>[]</c> for a seat that is still in, and read only when <see cref="OutTurn"/> is set.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required string OutReasons { get; init; }

        /// <summary>The final place of the seat in the match.</summary>
        /// <remarks>
        /// <para>Purpose: Restores the seat's place for the result screen.</para>
        /// <para>When to use: Set from the <c>place</c> column by the query in <see cref="SeatsTable.Read"/>, which then reads it to build the <see cref="MatchSeat"/>.</para>
        /// <para>Expected outcome: 1 for the winner; null until the seat's place is decided.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required int? Place { get; init; }

        /// <summary>Whether the seat is offered tactical battles.</summary>
        /// <remarks>
        /// <para>Purpose: Restores the seat's choice to be asked to fight battles or not.</para>
        /// <para>When to use: Set from the <c>offers_battles</c> column by the query in <see cref="SeatsTable.Read"/>, which then reads it to build the <see cref="MatchSeat"/>.</para>
        /// <para>Expected outcome: True for a nonzero column, which the table's default of 1 makes the usual case.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required bool OffersBattles { get; init; }

        /// <summary>Gets the stored side code.</summary>
        /// <remarks>
        /// <para>Purpose: Carries the code text to the checks.</para>
        /// <para>When to use: Inside the table.</para>
        /// <para>Expected outcome: The text of the column.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public string Code { get; init; } = string.Empty;

        /// <summary>Gets the stored model settings.</summary>
        /// <remarks>
        /// <para>Purpose: Carries them to the seat.</para>
        /// <para>When to use: Inside the table.</para>
        /// <para>Expected outcome: Null when the columns are empty.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public SeatCommander? Commander { get; init; }

        /// <summary>Gets the stored tally.</summary>
        /// <remarks>
        /// <para>Purpose: Carries it to the seat.</para>
        /// <para>When to use: Inside the table.</para>
        /// <para>Expected outcome: The tally of the columns.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public CommanderTally Tally { get; init; } = CommanderTally.Empty;

        /// <summary>Gets whether a person held the seat before.</summary>
        /// <remarks>
        /// <para>Purpose: Carries the flag to the check.</para>
        /// <para>When to use: Inside the table.</para>
        /// <para>Expected outcome: The flag of the column.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public bool WasHuman { get; init; }

        /// <summary>Gets the nickname the former person had.</summary>
        /// <remarks>
        /// <para>Purpose: Carries it to the seat.</para>
        /// <para>When to use: Inside the table.</para>
        /// <para>Expected outcome: The text of the column, or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public string? FormerNickname { get; init; }

        /// <summary>Gets whether the stand-in commander plays the seat for a person.</summary>
        /// <remarks>
        /// <para>Purpose: Carries the flag to the check and to the seat.</para>
        /// <para>When to use: Inside the table.</para>
        /// <para>Expected outcome: The flag of the column.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public bool StandIn { get; init; }
    }

    /// <summary>The text of a provider sort.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the sort in the column's fixed words.</para>
    /// <para>When to use: When a seat with model settings is written.</para>
    /// <para>Expected outcome: <c>throughput</c>, <c>price</c>, <c>latency</c> or <c>nitro</c>.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a sort.</para>
    /// </remarks>
    /// <param name="sort">The sort.</param>
    private static string ProviderSortText(ProviderSort sort) => sort switch
    {
        ProviderSort.Throughput => "throughput",
        ProviderSort.Price => "price",
        ProviderSort.Latency => "latency",
        ProviderSort.Nitro => "nitro",
        _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, "Not a provider sort."),
    };

    /// <summary>Reads a provider sort.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="ProviderSortText"/>.</para>
    /// <para>When to use: When a seat with model settings is read.</para>
    /// <para>Expected outcome: The sort, or throughput for a null column.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for an unknown word.</para>
    /// </remarks>
    /// <param name="text">The stored text.</param>
    private static ProviderSort ParseProviderSort(string? text) => text is null ? ProviderSort.Throughput : StoredText.Find<ProviderSort>(text, ProviderSortText);
}
