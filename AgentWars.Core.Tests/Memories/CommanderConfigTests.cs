using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage.Tables;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Memories;

/// <summary>Tests the stored campaigns, postures, operations and notes of the commanders.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's stores for the campaign objective, the posture and the operation memory, and tries the rest of the commander config keys.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: Values round trip per seat, a bad entry costs only itself, and the keys have the reference's names and shapes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderConfigTests
{
    /// <summary>The two seats that these tests give memories to.</summary>
    /// <remarks>
    /// <para>Purpose: A state with several seats shows that one seat's entry never leaks into another.</para>
    /// <para>When to use: By every test of this class.</para>
    /// <para>Expected outcome: Seat 1 and seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId[] Seats = [new SeatId(1), new SeatId(2)];

    /// <summary>Gives the tests real hexes of the global map.</summary>
    /// <remarks>
    /// <para>Purpose: A stored hex must be a real H3 cell.</para>
    /// <para>When to use: By every test of this class.</para>
    /// <para>Expected outcome: Eight distinct strategic hexes, in sorted order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static HexCell[] Land() => [.. StoredStates.Map("global").Hexes.Keys.Order().Take(8)];

    /// <summary>Gives the tests a state to read into.</summary>
    /// <remarks>
    /// <para>Purpose: Reading a config key needs seats to put the memory in.</para>
    /// <para>When to use: By every test of this class.</para>
    /// <para>Expected outcome: The opening state of six seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Opening() => StoredStates.SixSeats();

    /// <summary>Reads one config key into the opening state.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test write the stored text of a value by hand, as the reference's tests do.</para>
    /// <para>When to use: To read a bad or an older value.</para>
    /// <para>Expected outcome: The state with the key's values read into the seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The config key.</param>
    /// <param name="json">The stored text.</param>
    private static MatchState ReadKey(string key, string json) =>
        new CommanderConfig().Read(new Dictionary<string, string> { [key] = json }, StoredStates.Map("global"), Opening());

    /// <summary>Writes a state's commander values and reads them into the opening state.</summary>
    /// <remarks>
    /// <para>Purpose: A round trip through the config text, without a file.</para>
    /// <para>When to use: To prove that a value survives.</para>
    /// <para>Expected outcome: The opening state with the written memory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state whose memory is written.</param>
    private static MatchState RoundTrip(MatchState state)
    {
        GameMap map = StoredStates.Map("global");
        Dictionary<string, string> values = new CommanderConfig().Write(map, state).ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        return new CommanderConfig().Read(values, map, Opening());
    }

    /// <summary>Gives seats of the opening state a memory.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the set-up of a test.</para>
    /// <para>When to use: Before a round trip.</para>
    /// <para>Expected outcome: The state whose first two seats hold the two memories.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">The memory of seat 1.</param>
    /// <param name="second">The memory of seat 2.</param>
    private static MatchState With(CommanderMemory first, CommanderMemory second) =>
        Opening().WithSeat(Seats[0], seat => seat with { Memory = first }).WithSeat(Seats[1], seat => seat with { Memory = second });

    /// <summary>Builds a plain campaign.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's tests use the same small campaign again and again.</para>
    /// <para>When to use: By the campaign tests.</para>
    /// <para>Expected outcome: An assault campaign with no staging hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="target">The target hex.</param>
    private static Campaign Plain(HexCell target) => new() { Target = target, Phase = CampaignPhase.Assault, Source = CampaignSource.Engine, ChosenTurn = 1 };

    /// <summary>Campaigns round trip for each seat, and a bad entry costs only itself.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's round trip case, with the cases of a wrong type and an empty staging hex.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: Both campaigns read back, a campaign with a number for its target is dropped, and an empty staging hex drops its entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CampaignsRoundTripPerSeatAndToleratesABadRow()
    {
        HexCell[] land = Land();
        var first = new Campaign { Target = land[0], Staging = land[1], Phase = CampaignPhase.Assemble, Source = CampaignSource.Engine, ChosenTurn = 4 };
        var second = new Campaign { Target = land[2], Staging = null, Phase = CampaignPhase.Assault, Source = CampaignSource.Commander, ChosenTurn = 9 };
        MatchState read = RoundTrip(With(new CommanderMemory { Campaign = first }, new CommanderMemory { Campaign = second }));
        Assert.Equal(first, read.Seats[0].Memory.Campaign);
        Assert.Equal(second, read.Seats[1].Memory.Campaign);
        string good = $"{{\"targetH3\":\"{land[2]}\",\"stagingH3\":null,\"phase\":\"assault\",\"source\":\"commander\",\"chosenTurn\":9}}";
        MatchState partly = ReadKey("campaign_objectives", $"{{\"seat1\":{{\"targetH3\":7}},\"seat2\":{good}}}");
        Assert.Null(partly.Seats[0].Memory.Campaign);
        Assert.Equal(second, partly.Seats[1].Memory.Campaign);
        MatchState emptyStaging = ReadKey("campaign_objectives", $"{{\"seat1\":{{\"targetH3\":\"{land[0]}\",\"stagingH3\":\"\",\"phase\":\"assemble\",\"source\":\"engine\",\"chosenTurn\":1}}}}");
        Assert.All(emptyStaging.Seats, seat => Assert.Null(seat.Memory.Campaign));
    }

    /// <summary>A sea objective round trips, and an older row reads back without the new fields.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's sea case.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: Every optional field survives, and a row without them has none and counts as a land campaign.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeaObjectiveRoundTripsAndAnOlderRowReadsBackWithoutTheNewFields()
    {
        HexCell[] land = Land();
        Campaign sea = Plain(land[0]) with { Approach = CampaignApproach.Sea, LiftLaunchedTurn = 7, LiftCancelledTurn = 8, Skipped = new CampaignSkip(land[1], 3), ChosenTurn = 4 };
        Assert.Equal(sea, RoundTrip(With(new CommanderMemory { Campaign = sea }, CommanderMemory.Empty)).Seats[0].Memory.Campaign);
        Campaign? older = ReadKey("campaign_objectives", $"{{\"seat1\":{{\"targetH3\":\"{land[0]}\",\"stagingH3\":null,\"phase\":\"assault\",\"source\":\"engine\",\"chosenTurn\":1}}}}").Seats[0].Memory.Campaign;
        Assert.Equal(Plain(land[0]), older);
        Assert.Null(older?.Approach);
        Assert.Equal(CampaignApproach.Land, older?.ApproachOrLand);
    }

    /// <summary>The nearest-unit flag survives only when it is exactly true.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's flag case.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: A true flag round trips, and the text <c>yes</c> reads as no flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNearestUnitFlagRoundTripsOnlyWhenItIsExactlyTrue()
    {
        HexCell[] land = Land();
        Campaign flagged = Plain(land[0]) with { NearestUnitReach = true };
        Assert.Equal(flagged, RoundTrip(With(new CommanderMemory { Campaign = flagged }, CommanderMemory.Empty)).Seats[0].Memory.Campaign);
        Campaign? text = ReadKey("campaign_objectives", $"{{\"seat1\":{{\"targetH3\":\"{land[0]}\",\"stagingH3\":null,\"phase\":\"assault\",\"source\":\"engine\",\"chosenTurn\":1,\"nearestUnitReach\":\"yes\"}}}}").Seats[0].Memory.Campaign;
        Assert.Equal(Plain(land[0]), text);
    }

    /// <summary>An unknown approach, a half-written skip or a bad lift turn drops the entry.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's bad-row cases for the approach, the skip and the lift cancel turn.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: Each of the four rows reads as no campaign.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="extra">The extra properties of a campaign that is otherwise valid.</param>
    [Theory]
    [InlineData("\"approach\":\"air\"")]
    [InlineData("\"skippedTargetH3\":\"S\"")]
    [InlineData("\"skippedTurn\":3")]
    [InlineData("\"liftCancelledTurn\":\"soon\"")]
    public void AnUnknownApproachOrAHalfWrittenSkipDropsTheEntry(string extra)
    {
        string row = $"{{\"seat1\":{{\"targetH3\":\"{Land()[0]}\",\"stagingH3\":null,\"phase\":\"assault\",\"source\":\"engine\",\"chosenTurn\":1,{extra}}}}}";
        Assert.All(ReadKey("campaign_objectives", row).Seats, seat => Assert.Null(seat.Memory.Campaign));
    }

    /// <summary>Postures round trip, and a bad entry leaves the other seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's posture case.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: A capitalized name, a fractional turn and text that is not JSON each read as no posture and keep the good seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APostureRoundTripsAndABadEntryLeavesTheOtherSeat()
    {
        MatchState read = RoundTrip(With(new CommanderMemory { Posture = new StoredPosture(Posture.Maritime, 4) }, new CommanderMemory { Posture = new StoredPosture(Posture.Blitz, 4) }));
        Assert.Equal(new StoredPosture(Posture.Maritime, 4), read.Seats[0].Memory.Posture);
        Assert.Equal(new StoredPosture(Posture.Blitz, 4), read.Seats[1].Memory.Posture);
        MatchState capital = ReadKey("postures", "{\"seat1\":{\"posture\":\"Maritime\",\"sinceTurn\":4},\"seat2\":{\"posture\":\"blitz\",\"sinceTurn\":4}}");
        Assert.Null(capital.Seats[0].Memory.Posture);
        Assert.Equal(new StoredPosture(Posture.Blitz, 4), capital.Seats[1].Memory.Posture);
        MatchState fraction = ReadKey("postures", "{\"seat1\":{\"posture\":\"maritime\",\"sinceTurn\":4.5},\"seat2\":{\"posture\":\"blitz\",\"sinceTurn\":4}}");
        Assert.Null(fraction.Seats[0].Memory.Posture);
        Assert.Equal(new StoredPosture(Posture.Blitz, 4), fraction.Seats[1].Memory.Posture);
        Assert.All(ReadKey("postures", "not-json").Seats, seat => Assert.Null(seat.Memory.Posture));
    }

    /// <summary>A seat with no posture has the overland settings.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's default case and proves the table's overland row equals the constants that it replaced.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: Overland is the default, and its settings are 0.5, 0.25 and a factor of 1 with land, sea, air order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingPostureMeansOverland()
    {
        Assert.Equal(Posture.Overland, Postures.Default);
        PostureSettings overland = PostureSettings.For(Postures.Default);
        Assert.Equal((0.5, false, 1, 0.25, 1, 0, 1.0), (overland.NavalPriorityCapShare, overland.MissilePriorityEveryCity, overland.CreditsCityUrbanFactor, overland.LiftGroundShare, overland.AirOperationSlotFactor, overland.EngineLaunchMaxDefenders, overland.CampaignAssaultFactor));
        Assert.Equal([OperationChoiceMethod.Land, OperationChoiceMethod.Sea, OperationChoiceMethod.Air], overland.MenuMethodOrder);
        Assert.Equal([OperationChoiceMethod.Sea, OperationChoiceMethod.Air, OperationChoiceMethod.Land], PostureSettings.For(Posture.Maritime).MenuMethodOrder);
        Assert.Equal([OperationChoiceMethod.Air, OperationChoiceMethod.Land, OperationChoiceMethod.Sea], PostureSettings.For(Posture.Blitz).MenuMethodOrder);
        Assert.Equal(("blitz", 6), (Postures.Name(Posture.Blitz), Postures.MinHoldTurns));
        Assert.Null(Postures.TryParse("Blitz"));
        Assert.Equal(Posture.Strangle, Postures.TryParse("strangle"));
    }

    /// <summary>Operations round trip for each seat, and a bad operation is dropped with its sibling kept.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's operation cases for the round trip, a stored land method, a campaign lift, a sail watch, a missing purpose and unknown values.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: Valid operations read back equal and sorted by ID, and each invalid one is dropped alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OperationsRoundTripAndABadOperationIsDroppedAlone()
    {
        HexCell[] land = Land();
        MatchUnit[] units = [.. StoredStates.SixSeats().Units.Take(6)];
        var sea = new Operation { Id = "seat1-op3", Method = OperationMethod.Sea, Objective = land[0], Muster = land[1], Landing = land[2], Units = [units[0].Id, units[1].Id], Carriers = [units[2].Id], Phase = OperationPhase.Transit, Source = OperationSource.Engine, LaunchedTurn = 3, PhaseTurn = 4, Purpose = OperationPurpose.Campaign, MinGroundUnits = 4, SailWatch = new SailWatch("a1-n1@" + land[1], 4), LandingRepicked = true };
        var air = new Operation { Id = "seat1-op1", Method = OperationMethod.Air, Objective = land[3], Muster = land[4], Units = [units[3].Id], Carriers = [units[4].Id], Phase = OperationPhase.Muster, Source = OperationSource.Commander, LaunchedTurn = 1, PhaseTurn = 1 };
        ImmutableArray<Operation> read = RoundTrip(With(new CommanderMemory { Operations = [sea, air] }, CommanderMemory.Empty)).Seats[0].Memory.Operations;
        Assert.Null(StateWalker.FirstDifference(new CommanderMemory { Operations = [air, sea] }, new CommanderMemory { Operations = read }));
        Assert.Equal(OperationPurpose.Raid, read[0].PurposeOrRaid);
        string valid = $"{{\"id\":\"seat1-op1\",\"method\":\"air\",\"objectiveH3\":\"{land[3]}\",\"musterH3\":\"{land[4]}\",\"landingH3\":null,\"unitIds\":[\"{units[3].Id}\"],\"carrierIds\":[\"{units[4].Id}\"],\"phase\":\"muster\",\"source\":\"commander\",\"launchedTurn\":1,\"phaseTurn\":1";
        string Row(string extra) => ReadKey("operations", $"{{\"seat1\":[{valid}{extra}}},{valid.Replace("seat1-op1", "seat1-op2", StringComparison.Ordinal)}}}]}}").Seats[0].Memory.Operations.Length.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal("2", Row(string.Empty));
        Assert.Equal("1", Row(",\"purpose\":\"conquest\""));
        Assert.Equal("1", Row(",\"minGroundUnits\":0"));
        Assert.Equal("1", Row(",\"minGroundUnits\":2.5"));
        Assert.Equal("2", Row(",\"sailWatch\":{\"shipHexKey\":\"\",\"sinceTurn\":3}"));
        Assert.Null(ReadKey("operations", $"{{\"seat1\":[{valid},\"sailWatch\":{{\"shipHexKey\":\"\",\"sinceTurn\":3}}}}]}}").Seats[0].Memory.Operations[0].SailWatch);
        Assert.Single(ReadKey("operations", $"{{\"seat1\":[{valid.Replace("\"air\"", "\"land\"", StringComparison.Ordinal)}}},{valid.Replace("seat1-op1", "seat1-op2", StringComparison.Ordinal)}}}]}}").Seats[0].Memory.Operations);
    }

    /// <summary>The next operation ID is the plain one, then the b suffix.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's ID case, and the exhausted case that the reference leaves with its last suffix.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: <c>seat1-op4</c>, then <c>seat1-op4b</c>, and <c>seat1-op4z</c> when all are taken.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NextOperationIdUsesThePlainIdThenTheBSuffix()
    {
        HexCell land = Land()[0];
        Operation Taking(string id) => new() { Id = id, Method = OperationMethod.Air, Objective = land, Muster = land, Phase = OperationPhase.Muster, Source = OperationSource.Engine, LaunchedTurn = 4, PhaseTurn = 4 };
        Assert.Equal("seat1-op4", OperationIds.Next("seat1", [], 4));
        Assert.Equal("seat1-op4b", OperationIds.Next("seat1", [Taking("seat1-op4")], 4));
        Assert.Equal("seat1-op4c", OperationIds.Next("seat1", [Taking("seat1-op4"), Taking("seat1-op4b")], 4));
        Assert.Equal("seat1-op4z", OperationIds.Next("seat1", [Taking("seat1-op4"), .. Enumerable.Range('b', 25).Select(code => Taking("seat1-op4" + (char)code))], 4));
        Assert.Equal("campaign", OperationIds.Campaign);
    }

    /// <summary>Offers, event turns and notes round trip without disturbing the operations.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's offer, event and note case.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: Each value reads back for its seat, an empty offer stores nothing, and a bad note reads as none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OfferEventAndNoteRowsRoundTripWithoutDisturbingOperations()
    {
        CommanderMemory first = new() { OperationOffer = new OperationOffer(4, null), OperationEventTurn = 6, OperationNote = new OperationNote(5, "operations are full.") };
        MatchState state = With(first, new CommanderMemory { OperationOffer = new OperationOffer(null, 3) });
        Dictionary<string, string> values = new CommanderConfig().Write(StoredStates.Map("global"), state).ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        Assert.Equal("{\"seat1\":{\"announcedTurn\":4,\"clearOfferTurn\":null},\"seat2\":{\"announcedTurn\":null,\"clearOfferTurn\":3}}", values["operation_offers"]);
        Assert.Equal("{\"seat1\":6}", values["operation_events"]);
        Assert.Equal("{\"seat1\":{\"turn\":5,\"text\":\"operations are full.\"}}", values["operation_notes"]);
        Assert.DoesNotContain("operations", values.Keys);
        MatchState read = RoundTrip(state);
        Assert.Null(StateWalker.FirstDifference(first, read.Seats[0].Memory));
        Assert.Equal(new OperationOffer(null, 3), read.Seats[1].Memory.OperationOffer);
        Assert.Null(ReadKey("operation_notes", "{\"seat1\":{\"turn\":\"x\",\"text\":\"a\"},\"seat2\":{\"turn\":3,\"text\":\"\"}}").Seats[0].Memory.OperationNote);
        Assert.Equal(OperationOffer.Empty, new CommanderMemory().OperationOffer);
    }

    /// <summary>The spared sides keep their listing turn, drop a bad entry and never write an empty list.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the config key of the sides that a commander spares, which the reference stores in its own module.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: Sides are written in text order, read back in that order, and an entry whose turn is not a whole number is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SparedSidesAndPlanPicksRoundTrip()
    {
        HexCell[] land = Land();
        MatchUnit[] units = [.. StoredStates.SixSeats().Units.Take(2)];
        CommanderMemory memory = new() { SparedSides = [new SparedSide(new SeatId(3), 9), new SparedSide(new SeatId(2), 4)], PlannedAttacks = [new PlannedAttack(units[0].Id, land[0]), new PlannedAttack(units[1].Id, land[1])] };
        Dictionary<string, string> values = new CommanderConfig().Write(StoredStates.Map("global"), With(memory, CommanderMemory.Empty)).ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        Assert.Equal("{\"seat1\":{\"seat2\":4,\"seat3\":9}}", values["hold_automatic_fire_against"]);
        CommanderMemory read = RoundTrip(With(memory, CommanderMemory.Empty)).Seats[0].Memory;
        Assert.Equal([new SparedSide(new SeatId(2), 4), new SparedSide(new SeatId(3), 9)], read.SparedSides);
        Assert.Equal(memory.PlannedAttacks, read.PlannedAttacks);
        Assert.True(read.Spares(new SeatId(2)));
        Assert.False(read.Spares(new SeatId(4)));
        Assert.Equal([new SparedSide(new SeatId(2), 4)], ReadKey("hold_automatic_fire_against", "{\"seat1\":{\"seat2\":4,\"seat3\":\"x\",\"nobody\":2}}").Seats[0].Memory.SparedSides);
    }

    /// <summary>The per-seat marks use the reference's keys.</summary>
    /// <remarks>
    /// <para>Purpose: The last consultation turn, the new contacts and the tool limit mark are stored under one key for each seat.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The keys are <c>ai_last_consultation_turn_seat1</c>, <c>fog_new_contacts_seat1</c> and <c>ai_tool_limit_exceeded_last_turn_seat1</c>, and they read back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMarksOfASeatHaveTheReferencesKeys()
    {
        MatchUnit[] units = [.. StoredStates.SixSeats().Units.Take(2)];
        CommanderMemory memory = new() { LastConsultationTurn = 12, NewContacts = [units[1].Id, units[0].Id], ToolLimitExceeded = true, LastAttackMix = new AttackMix(3, ["seat1"], ["seat2"]) };
        Dictionary<string, string> values = new CommanderConfig().Write(StoredStates.Map("global"), With(memory, CommanderMemory.Empty)).ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        Assert.Equal("12", values["ai_last_consultation_turn_seat1"]);
        Assert.Equal("1", values["ai_tool_limit_exceeded_last_turn_seat1"]);
        Assert.Equal($"[\"{units[1].Id}\",\"{units[0].Id}\"]", values["fog_new_contacts_seat1"]);
        Assert.Equal("{\"seat1\":{\"turnNumber\":3,\"aiAttackers\":[\"seat1\"],\"hittableHumans\":[\"seat2\"]}}", values["attack_mixes"]);
        Assert.Null(StateWalker.FirstDifference(memory, RoundTrip(With(memory, CommanderMemory.Empty)).Seats[0].Memory));
        Assert.Empty(new CommanderConfig().Write(StoredStates.Map("global"), Opening()));
    }
}
