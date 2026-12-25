using System.Collections.Immutable;
using System.Text;
using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Tests the JSON form of protocol messages.</summary>
/// <remarks>
/// <para>Purpose: Proves the documented wire format, that every edit kind and a real view survive a round trip, and that bad lines are refused as invalid messages.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageCodecTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A cell that the edit tests use.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the edits a hex whose text is known.</para>
    /// <para>When to use: In the tests below.</para>
    /// <para>Expected outcome: A resolution 3 cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell Cell = HexCell.Parse("83391afffffffff");

    /// <summary>A unit that the tests use.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the edits a unit whose text is known.</para>
    /// <para>When to use: In the tests below.</para>
    /// <para>Expected outcome: The first infantry unit of the first human side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly UnitId Unit = new(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 1);

    /// <summary>A Ready request encodes to the documented text.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the wire format of the commonest message.</para>
    /// <para>When to use: Run it after a change to the codec.</para>
    /// <para>Expected outcome: Camel-case JSON with the kind first and the cell and unit as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReadyRequestEncodesToTheDocumentedJson()
    {
        ClientMessage message = new ReadyRequest(2, OrderSet.Empty with { Moves = [new UnitMove(Unit, Cell)] });

        string json = Encoding.UTF8.GetString(MessageCodec.Encode(message));

        Assert.Equal("""{"kind":"ready","turnNumber":2,"orders":{"boardings":[],"moves":[{"unit":"h1-i1","to":"83391afffffffff"}],"rangedAttacks":[],"airStrikes":[],"ferries":[],"airDrops":[],"missileLaunches":[]}}""", json);
    }

    /// <summary>A batch of edits keeps both of its kinds through a round trip.</summary>
    /// <remarks>
    /// <para>Purpose: The batch is a message of its own, with the edits' kinds inside it.</para>
    /// <para>When to use: Run it after a change to the codec.</para>
    /// <para>Expected outcome: The turn, the order and each edit come back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABatchOfEditsRoundTrips()
    {
        var sent = new EditBatchRequest(4, [new SetQueueEdit(Cell, [new QueueEntry(QueueItem.Infantry, 2)]), new KeepBuildingEdit(Cell, true)]);

        var decoded = Assert.IsType<EditBatchRequest>(MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(sent)));

        Assert.Equal(4, decoded.TurnNumber);
        Assert.Equal(2, decoded.Edits.Length);
        Assert.Equal([new QueueEntry(QueueItem.Infantry, 2)], Assert.IsType<SetQueueEdit>(decoded.Edits[0]).Entries);
        Assert.Equal(sent.Edits[1], decoded.Edits[1]);
    }

    /// <summary>A playback message keeps the hexes lost without a fight, and an older one without them decodes to none.</summary>
    /// <remarks>
    /// <para>Purpose: The field is optional, so a host that does not send it still reads.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The hex round trips, and the message without the field has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlaybackCarriesTheLostHexesAndMayLeaveThemOut()
    {
        var sent = new TurnPlayed(new AgentWars.Core.Turns.TurnPlayback(2)) { LostHexes = [Cell] };

        var decoded = Assert.IsType<TurnPlayed>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(sent)));
        var without = Assert.IsType<TurnPlayed>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(sent with { LostHexes = [] })));

        Assert.Equal([Cell], decoded.LostHexes);
        Assert.Empty(without.LostHexes);
    }

    /// <summary>The request to hand a seat to an AI commander has its documented JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the wire form of the handover request and that it decodes to the same seat.</para>
    /// <para>When to use: Run it after a change to the codec or the request.</para>
    /// <para>Expected outcome: The kind <c>handSeatToAi</c> with the seat's text, and the same seat back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHandoverRequestRoundTrips()
    {
        ClientMessage message = new HandSeatToAiRequest(new SeatId(3));

        byte[] bytes = MessageCodec.Encode(message);

        Assert.Equal(new HandSeatToAiRequest(new SeatId(3)), MessageCodec.Decode<ClientMessage>(bytes));
        Assert.Contains("\"kind\":\"handSeatToAi\"", Encoding.UTF8.GetString(bytes), StringComparison.Ordinal);
    }

    /// <summary>A Ready with a boarding decodes to the same row, and a Ready without the list decodes to none.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the wire form of a boarding order and that a client that leaves the list out still works.</para>
    /// <para>When to use: Run it after a change to the codec or to the order set.</para>
    /// <para>Expected outcome: One row with the same unit and carrier, and an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReadyCarriesBoardingsAndMayLeaveThemOut()
    {
        var carrier = new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Naval, 1);
        ClientMessage message = new ReadyRequest(2, OrderSet.Empty with { Boardings = [new BoardingOrder(Unit, carrier)] });

        var decoded = Assert.IsType<ReadyRequest>(MessageCodec.Decode<ClientMessage>(MessageCodec.Encode(message)));
        var without = Assert.IsType<ReadyRequest>(MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes("""{"kind":"ready","turnNumber":2,"orders":{"moves":[]}}""")));

        Assert.Equal([new BoardingOrder(Unit, carrier)], decoded.Orders.Boardings);
        Assert.Empty(without.Orders.Normalized().Boardings);
    }

    /// <summary>The commander status row carries its optional absence flags and reads without them.</summary>
    /// <remarks>
    /// <para>Purpose: A client or host that lacks a field must behave as before, so a missing flag reads as no.</para>
    /// <para>When to use: Run it after a change to the status row.</para>
    /// <para>Expected outcome: The flags survive a round trip, and a row without them decodes with null flags.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACommanderStatusRowCarriesItsAbsenceFlagsAndMayLeaveThemOut()
    {
        var row = new CommanderStatusRow(new SeatId(2), CommanderState.StandingOrders, false, false, 0, 0, 0) { NoModel = true, NoUnitsInBattle = true };

        var decoded = Assert.IsType<CommanderStatusUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(new CommanderStatusUpdate([row]))));
        var plain = Assert.IsType<CommanderStatusUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(new CommanderStatusUpdate([row with { NoModel = null, NoUnitsInBattle = null }]))));

        Assert.Equal((true, true), (decoded.Rows[0].NoModel, decoded.Rows[0].NoUnitsInBattle));
        Assert.Equal((null, null), (plain.Rows[0].NoModel, plain.Rows[0].NoUnitsInBattle));
    }

    /// <summary>Every edit kind survives a round trip.</summary>
    /// <remarks>
    /// <para>Purpose: Proves each edit type has a kind and keeps its fields, including empty and null ones.</para>
    /// <para>When to use: Run it after a change to the codec or to an edit type.</para>
    /// <para>Expected outcome: The decoded edit has the same type and the same fields.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryEditKindRoundTrips()
    {
        SeatEdit[] edits =
        [
            new AssignOrderEdit(Unit, StandingOrderType.March, Cell, null, null, [Cell], true),
            new CancelOrderEdit(Unit),
            new SetQueueEdit(Cell, []),
            new KeepBuildingEdit(Cell, true),
            new PlaceHireEdit(HireKind.Raise, Cell, UnitType.Infantry, 2, null),
            new RemoveHireEdit(3),
            new DismissMercenaryEdit(Unit),
            new SetCargoSlotEdit(Unit, 2, Unit),
            new SetCargoSlotEdit(Unit, 1, null),
        ];

        foreach (SeatEdit edit in edits)
        {
            var decoded = Assert.IsType<EditRequest>(MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new EditRequest(4, edit))));

            Assert.Equal(edit.GetType(), decoded.Edit.GetType());
            Assert.Equal(4, decoded.TurnNumber);
            Assert.Equal(Describe(edit), Describe(decoded.Edit));
        }
    }

    /// <summary>The observe request round trips.</summary>
    /// <remarks>
    /// <para>Purpose: A missing derived-type entry or a null seat would fail only on the wire.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The request keeps its seat, and a null seat stays null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ObserveRequestRoundTrips()
    {
        var seat = Assert.IsType<ObserveRequest>(MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new ObserveRequest(new SeatId(2)))));
        var every = Assert.IsType<ObserveRequest>(MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new ObserveRequest(null))));

        Assert.Equal(new SeatId(2), seat.ViewAs);
        Assert.Null(every.ViewAs);
    }

    /// <summary>The two message requests round trip, with a recipient, with Public and with text that JSON must escape.</summary>
    /// <remarks>
    /// <para>Purpose: A missing derived-type entry, a null recipient or an escape would fail only on the wire.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The documented JSON, and the same request after a round trip. A text of 280 characters with quotes, a backslash, a new line and a letter outside the first plane is kept whole.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MessageRequestsRoundTrip()
    {
        string hard = string.Concat(Enumerable.Repeat("a\"b\\c\nde\U0001F600", 28));
        var stage = new StageMessageRequest(3, new SeatId(2), hard);
        var publicStage = new StageMessageRequest(3, null, "To everyone.");
        var cancel = new CancelMessageRequest(3, new SeatId(2));
        var publicCancel = new CancelMessageRequest(3, null);

        Assert.Equal(280, hard.Length);
        Assert.Equal(stage, MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(stage)));
        Assert.Equal(publicStage, MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(publicStage)));
        Assert.Equal(cancel, MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(cancel)));
        Assert.Equal(publicCancel, MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(publicCancel)));
        Assert.Equal("""{"kind":"stageMessage","turnNumber":3,"to":null,"text":"To everyone."}""", Encoding.UTF8.GetString(MessageCodec.Encode<ClientMessage>(publicStage)));
    }

    /// <summary>A message request without its recipient is unreadable.</summary>
    /// <remarks>
    /// <para>Purpose: A client that forgets the field must never write to Public by accident.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A format exception for a stage and for a cancel without the field, and a null recipient when the field is null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMessageRequestWithoutARecipientIsUnreadable()
    {
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes("""{"kind":"stageMessage","turnNumber":1,"text":"Hello."}""")));
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes("""{"kind":"cancelMessage","turnNumber":1}""")));
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes("""{"kind":"stageMessage","turnNumber":1,"to":2}""")));
        Assert.Null(Assert.IsType<StageMessageRequest>(MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes("""{"kind":"stageMessage","turnNumber":1,"to":null,"text":"Hello."}"""))).To);
    }

    /// <summary>A part of messages survives a round trip, with its restart mark and a missing recipient.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the wire form of the messages update, with hard characters and a Public line.</para>
    /// <para>When to use: Run it after a change to the update or to the codec.</para>
    /// <para>Expected outcome: The decoded update equals the lines, and the Public recipient is written as null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MessagesUpdateRoundTrips()
    {
        string hard = "a\"b\\c\nd\U0001F600";
        var update = new MessagesUpdate(true, [new MessageLine(new SeatId(2), new SeatId(1), hard, 4), new MessageLine(new SeatId(3), null, "To everyone.", 5)]);

        var decoded = Assert.IsType<MessagesUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(update)));

        Assert.True(decoded.IsRestart);
        Assert.Equal(update.Messages, decoded.Messages);
        Assert.Contains("\"kind\":\"messages\"", Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(update)), StringComparison.Ordinal);
        Assert.Contains("\"to\":null", Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(update)), StringComparison.Ordinal);
    }

    /// <summary>A line written in a battle keeps its mark, and a line from a host that does not send it is not marked.</summary>
    /// <remarks>
    /// <para>Purpose: The chat and the reports mark a battle's messages, and an older line has no such field.</para>
    /// <para>When to use: Run it after a change to the line or to the codec.</para>
    /// <para>Expected outcome: The marked line decodes marked, an unmarked line decodes unmarked, and the text of a line holds no battle or beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarkedMessageLineRoundTripsAndAnOldLineIsNotMarked()
    {
        var update = new MessagesUpdate(false, [new MessageLine(new SeatId(2), new SeatId(1), "In the thick of it.", 4) { InBattle = true }, new MessageLine(new SeatId(3), null, "Plain.", 5)]);

        var decoded = Assert.IsType<MessagesUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(update)));
        string text = Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(update));
        string oldText = Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(new MessagesUpdate(false, [new MessageLine(new SeatId(2), new SeatId(1), "Old.", 3)]))).Replace(",\"inBattle\":false", string.Empty, StringComparison.Ordinal);
        var old = Assert.IsType<MessagesUpdate>(MessageCodec.Decode<HostMessage>(Encoding.UTF8.GetBytes(oldText)));

        Assert.Equal([true, false], decoded.Messages.Select(line => line.InBattle));
        Assert.DoesNotContain("beat", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("battleId", text, StringComparison.OrdinalIgnoreCase);
        Assert.False(Assert.Single(old.Messages).InBattle);
    }

    /// <summary>A line that the stand-in commander wrote keeps its mark, and a line from a host that does not send it is not marked.</summary>
    /// <remarks>
    /// <para>Purpose: The chat names a stand-in's line as such, and an older line has no such field.</para>
    /// <para>When to use: Run it after a change to the line or to the codec.</para>
    /// <para>Expected outcome: The marked line decodes marked and the others unmarked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStandInLineRoundTripsAndAnOldLineIsNotMarked()
    {
        var update = new MessagesUpdate(false, [new MessageLine(new SeatId(2), null, "Holding the line.", 4) { FromStandIn = true }, new MessageLine(new SeatId(3), null, "Plain.", 5)]);

        var decoded = Assert.IsType<MessagesUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(update)));
        string oldText = Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(update)).Replace(",\"fromStandIn\":false", string.Empty, StringComparison.Ordinal).Replace(",\"fromStandIn\":true", string.Empty, StringComparison.Ordinal);
        var old = Assert.IsType<MessagesUpdate>(MessageCodec.Decode<HostMessage>(Encoding.UTF8.GetBytes(oldText)));

        Assert.Equal([true, false], decoded.Messages.Select(line => line.FromStandIn));
        Assert.All(old.Messages, line => Assert.False(line.FromStandIn));
    }

    /// <summary>A request to change the options survives a round trip, and the options fixed at the start cannot ride on it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the wire form of the request, that a field the request does not have is ignored, and that a missing or unknown value makes the line unreadable, so a socket never carries invalid options.</para>
    /// <para>When to use: Run it after a change to the request or to the codec.</para>
    /// <para>Expected outcome: The decoded request equals the original, extra fields change nothing, and bad lines raise a format exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChangeOptionsRequestRoundTripsAndRefusesBadValues()
    {
        var request = new ChangeOptionsRequest(false, AgreementOptions.Default with { NoEntryZone = AgreementAllowance.Off, JointAction = AgreementAllowance.Exclusive });
        string text = Encoding.UTF8.GetString(MessageCodec.Encode<ClientMessage>(request));
        string withExtras = text.Replace("{\"kind\":\"changeOptions\",", "{\"kind\":\"changeOptions\",\"knockedOutMayMessage\":true,\"revealDirectMessages\":true,", StringComparison.Ordinal);

        Assert.Equal(request, MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes(text)));
        Assert.Equal(request, MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes(withExtras)));
        Assert.Contains("\"noEntryZone\":\"off\"", text, StringComparison.Ordinal);
        Assert.Equal(["AiMessages", "Agreements", "AiOnlyBattles", "BeatLimit", "HumanBattles", "SightCues", "TurnTimer", "PlayerDrops", "PauseOnDisconnect", "HumanBeatLimit"], typeof(ChangeOptionsRequest).GetProperties().Where(property => property.DeclaringType == typeof(ChangeOptionsRequest) && property.Name != "EqualityContract").Select(property => property.Name));
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes("""{"kind":"changeOptions","aiMessages":true}""")));
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes("""{"kind":"changeOptions","aiMessages":true,"agreements":null}""")));
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes(text.Replace("\"off\"", "\"sometimes\"", StringComparison.Ordinal))));
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes(text.Replace("\"off\"", "0", StringComparison.Ordinal))));
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes("""{"kind":"changeOptions","aiMessages":true,"agreements":{"nonAggression":"off"}}""")));
    }

    /// <summary>A players message carries whether a seat can go to the AI, and an older host's message reads as false.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the new field of a row round-trips and that a row without it, as an older host sends it, decodes with it false.</para>
    /// <para>When to use: Run it after a change to the players message or to the codec.</para>
    /// <para>Expected outcome: The decoded message equals the original, and the line with the field cut out decodes with every row false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlayersRowCarriesCanHandToAiAndAnOlderRowReadsAsFalse()
    {
        var update = new PlayersUpdate([new PlayerRow(new SeatId(3), null, PlayerPresence.Open, false, false, null) { CanHandToAi = true }], true, false);
        string text = Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(update));
        string old = text.Replace(",\"canHandToAi\":true", string.Empty, StringComparison.Ordinal);

        var same = (PlayersUpdate)MessageCodec.Decode<HostMessage>(Encoding.UTF8.GetBytes(text));
        var older = (PlayersUpdate)MessageCodec.Decode<HostMessage>(Encoding.UTF8.GetBytes(old));

        Assert.Contains("\"canHandToAi\":true", text, StringComparison.Ordinal);
        Assert.DoesNotContain("canHandToAi", old, StringComparison.Ordinal);
        Assert.True(same.Rows[0].CanHandToAi);
        Assert.False(older.Rows[0].CanHandToAi);
    }

    /// <summary>The elapsed times of a players row and a commander row round-trip, and an older host's rows read as none.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the optional away time and last consultation time travel as elapsed milliseconds and may be missing.</para>
    /// <para>When to use: Run it after a change to those messages or to the codec.</para>
    /// <para>Expected outcome: The decoded rows carry the values, and rows with the fields cut out decode with null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ElapsedTimesRoundTripAndAnOlderRowReadsAsNone()
    {
        var players = new PlayersUpdate([new PlayerRow(new SeatId(3), "Halyard", PlayerPresence.Away, false, false, null) { AwayMilliseconds = 41_000 }], true, false);
        var status = new CommanderStatusUpdate([new CommanderStatusRow(new SeatId(2), CommanderState.Ready, true, false, 0.1, 2, 5000) { LastConsultAgoMilliseconds = 12_000 }]);
        string playersText = Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(players));
        string statusText = Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(status));

        var samePlayers = (PlayersUpdate)MessageCodec.Decode<HostMessage>(Encoding.UTF8.GetBytes(playersText));
        var sameStatus = (CommanderStatusUpdate)MessageCodec.Decode<HostMessage>(Encoding.UTF8.GetBytes(statusText));
        var olderPlayers = (PlayersUpdate)MessageCodec.Decode<HostMessage>(Encoding.UTF8.GetBytes(playersText.Replace(",\"awayMilliseconds\":41000", string.Empty, StringComparison.Ordinal)));
        var olderStatus = (CommanderStatusUpdate)MessageCodec.Decode<HostMessage>(Encoding.UTF8.GetBytes(statusText.Replace(",\"lastConsultAgoMilliseconds\":12000", string.Empty, StringComparison.Ordinal)));

        Assert.Equal(41_000, samePlayers.Rows[0].AwayMilliseconds);
        Assert.Equal(12_000, sameStatus.Rows[0].LastConsultAgoMilliseconds);
        Assert.Null(olderPlayers.Rows[0].AwayMilliseconds);
        Assert.Null(olderStatus.Rows[0].LastConsultAgoMilliseconds);
    }

    /// <summary>A line from a client that predates the battle options still decodes.</summary>
    /// <remarks>
    /// <para>Purpose: An older client sends the change of options with no battle fields. The host must read it as a change of the messages and agreements alone, and leave the battle options as they are.</para>
    /// <para>When to use: Run it after a change to the request or to the codec.</para>
    /// <para>Expected outcome: The line, with the three battle fields cut out of its wire form, decodes to a request whose battle fields are null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChangeOptionsLineWithNoBattleFieldsDecodesWithThemNull()
    {
        var request = new ChangeOptionsRequest(true, AgreementOptions.Default, AiOnlyBattles.Balanced, "30", HumanBattles.Every);
        string text = Encoding.UTF8.GetString(MessageCodec.Encode<ClientMessage>(request));
        string old = System.Text.RegularExpressions.Regex.Replace(text, ",\"(aiOnlyBattles|beatLimit|humanBattles)\":(null|\"[^\"]*\")", string.Empty);

        var decoded = (ChangeOptionsRequest)MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes(old));

        Assert.Contains("\"humanBattles\":", text, StringComparison.Ordinal);
        Assert.DoesNotContain("humanBattles", old, StringComparison.Ordinal);
        Assert.Equal(new ChangeOptionsRequest(true, AgreementOptions.Default), decoded);
        Assert.Null(decoded.AiOnlyBattles);
        Assert.Null(decoded.BeatLimit);
        Assert.Null(decoded.HumanBattles);
    }

    /// <summary>A real view and its seat statuses survive a round trip.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the whole view, with its cells, units, owners and enums, has a wire form that reads back the same.</para>
    /// <para>When to use: Run it after a change to the view or to the codec.</para>
    /// <para>Expected outcome: The decoded view encodes to the same text, and the seat status is the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task SeatViewUpdateRoundTrips()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 2);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        MatchView view = (await client.WaitForViewAsync(_ => true)).View;
        view = view with { Settings = view.Settings with { Battles = new BattleSettings(AiOnlyBattles.Random, null, HumanBattles.HumanAgainstAi) } };
        HostMessage message = new SeatViewUpdate(view, [new SeatStatus(new SeatId(1), SeatKind.Human, "Player 1", SeatPhase.Ready)]);

        byte[] encoded = MessageCodec.Encode(message);
        var decoded = Assert.IsType<SeatViewUpdate>(MessageCodec.Decode<HostMessage>(encoded));

        Assert.Equal(encoded, MessageCodec.Encode<HostMessage>(decoded));
        Assert.Equal((view.Seat, view.TurnNumber), (decoded.View.Seat, decoded.View.TurnNumber));
        Assert.Equal(view.Own.Units, decoded.View.Own.Units);
        Assert.Equal(view.Settings.Battles, decoded.View.Settings.Battles);
        Assert.Equal(new SeatStatus(new SeatId(1), SeatKind.Human, "Player 1", SeatPhase.Ready), Assert.Single(decoded.Seats));
    }

    /// <summary>A finished view's revealed doctrine crosses the wire in the codec's enum words.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that clients receive the doctrine of an AI seat after the match, written as camelCase text.</para>
    /// <para>When to use: Run it after a change to the seat summary or to the codec.</para>
    /// <para>Expected outcome: The text holds "cautious", and the decoded seat holds the original doctrine.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ARevealedDoctrineRoundTrips()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 2);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        MatchView view = (await client.WaitForViewAsync(_ => true)).View;
        var drawn = new AgentWars.Core.State.SeatDoctrine(DoctrineChoice.Random, Doctrine.Cautious);
        MatchView finished = view with { Seats = [.. view.Seats.Select((seat, at) => at == 0 ? seat with { RevealedDoctrine = drawn } : seat)] };

        byte[] encoded = MessageCodec.Encode<HostMessage>(new SeatViewUpdate(finished, []));
        var decoded = Assert.IsType<SeatViewUpdate>(MessageCodec.Decode<HostMessage>(encoded));

        Assert.Contains("\"doctrine\":\"cautious\"", Encoding.UTF8.GetString(encoded), StringComparison.Ordinal);
        Assert.Equal(drawn, decoded.View.Seats[0].RevealedDoctrine);
    }

    /// <summary>Lines that are not valid messages are refused with a format error.</summary>
    /// <remarks>
    /// <para>Purpose: Proves unknown kinds, missing fields, bad cell, unit and seat text and non-JSON lines never reach the host.</para>
    /// <para>When to use: Run it after a change to the codec.</para>
    /// <para>Expected outcome: Each line throws a format exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="json">The line.</param>
    [Theory]
    [InlineData("""{"kind":"ready","turnNumber":1}""")]
    [InlineData("""{"kind":"ready","turnNumber":1,"moves":null}""")]
    [InlineData("""{"kind":"ready","turnNumber":1,"moves":[{"unit":null,"to":"83391afffffffff"}]}""")]
    [InlineData("""{"kind":"ready","turnNumber":1,"moves":[{"unit":"h1-i1","to":"nothex"}]}""")]
    [InlineData("""{"kind":"ready","turnNumber":1,"moves":[{"unit":"h9-i1","to":"83391afffffffff"}]}""")]
    [InlineData("""{"kind":"edit","turnNumber":1,"edit":{"kind":"explode"}}""")]
    [InlineData("""{"kind":"edit","turnNumber":1,"edit":null}""")]
    [InlineData("""{"kind":"edit","turnNumber":1,"edit":{"kind":"cancelOrder","unit":"zzz"}}""")]
    [InlineData("""{"kind":"edit","turnNumber":1,"edit":{"kind":"placeHire","hiring":"raise","cell":"83391afffffffff","type":"dragon","count":1,"neutralUnit":null}}""")]
    [InlineData("""{"kind":"explode"}""")]
    [InlineData("""{"turnNumber":1,"moves":[]}""")]
    [InlineData("""{"kind":"claimSeat","seat":"seat7"}""")]
    [InlineData("""{"kind":"claimSeat"}""")]
    [InlineData("""{"kind":"claimSeat","seat":"\ud800"}""")]
    [InlineData("null")]
    [InlineData("xx")]
    public void BadLineThrowsFormatException(string json) =>
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes(json)));

    /// <summary>A statistics update round trips.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the new message kind and its two lists survive the codec.</para>
    /// <para>When to use: Run it after a change to the message.</para>
    /// <para>Expected outcome: The decoded update equals the original and the text names the kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStatisticsUpdateRoundTrips()
    {
        var update = new StatisticsUpdate(true)
        {
            Sides = [new AgentWars.Core.Statistics.SideStatistics { Seat = new SeatId(2), TurnNumber = 3, BuiltUnits = new(1, 2, 3, 4, 5), MercenaryUnits = new(0, 1, 0, 0, 0), Hexes = 9, ProductionPerTurn = 4, StoredPoints = 2, Treasury = 50, UpkeepPerTurn = 1, UnitsLost = 2, CostUsd = 0.125, IsOut = false }],
            Taken = [new AgentWars.Core.Statistics.HexesTaken(3, new SeatId(2), new SeatId(1), 4)],
        };

        byte[] bytes = MessageCodec.Encode<HostMessage>(update);
        var back = (StatisticsUpdate)MessageCodec.Decode<HostMessage>(bytes);

        Assert.Contains("\"kind\":\"statistics\"", Encoding.UTF8.GetString(bytes), StringComparison.Ordinal);
        Assert.True(back.IsRestart);
        Assert.Equal(update.Sides, back.Sides);
        Assert.Equal(update.Taken, back.Taken);
    }

    /// <summary>A line that is not valid UTF-8 is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves broken bytes cannot reach the host as text.</para>
    /// <para>When to use: Run it after a change to the codec.</para>
    /// <para>Expected outcome: A format exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InvalidUtf8ThrowsFormatException()
    {
        byte[] line = [.. "{\"kind\":\"claimSeat\",\"seat\":\""u8, 0xFF, .. "\"}"u8];

        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(line));
    }

    /// <summary>Writes an edit as text, so two edits can be compared by content.</summary>
    /// <remarks>
    /// <para>Purpose: Edit records hold arrays, which do not compare by content, so the test compares their encoded text.</para>
    /// <para>When to use: By the round trip test.</para>
    /// <para>Expected outcome: The encoded edit.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    private static string Describe(SeatEdit edit) => Encoding.UTF8.GetString(MessageCodec.Encode<ClientMessage>(new EditRequest(0, edit)));
}
