using AgentWars.Core.Replies;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Reads the row lists of a reply the way the reference's row tests do.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's tests of production rows, air drops, missile launches and the held fire list that the reader's own tests do not cover.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplyRowTableTests
{
    private const string AirDropInvalid = "airDrops entry dropped: requires unitId and valid destination hex code.";
    private const string MissileInvalid = "missileLaunches entry dropped: requires unitId and a valid targetHexCode.";
    private const string MissileInBattle = "missileLaunches dropped: missiles cannot launch during a battle.";
    private const string NotAList = "holdAutomaticFireAgainst dropped: expected a list of side codes.";

    [Fact]
    public void TwoBuildQueuesAreKeptWithNoDrops()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"productionOrders\":[{{\"action\":\"set_build_queue\",\"hex\":{ReplyFixture.Q(fixture.CodeA)},\"unitType\":\"infantry\",\"count\":3}},{{\"action\":\"set_build_queue\",\"hex\":{ReplyFixture.Q(fixture.CodeB)},\"unitType\":\"air\",\"count\":2}}]}}", production: true)!;

        Assert.Equal(2, reply.Production.Length);
        Assert.Empty(reply.ProductionDrops);
    }

    [Fact]
    public void ACountOfZeroOrOver99IsRefused()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        string hex = ReplyFixture.Q(fixture.CodeA);

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"productionOrders\":[{{\"action\":\"set_build_queue\",\"hex\":{hex},\"unitType\":\"infantry\",\"count\":0}},{{\"action\":\"set_build_queue\",\"hex\":{hex},\"unitType\":\"naval\",\"count\":100}}]}}", production: true)!;

        Assert.Empty(reply.Production);
        Assert.Equal(2, reply.ProductionDrops.Length);
    }

    [Theory]
    [InlineData("fortification")]
    [InlineData("credits")]
    public void AFortificationOrCreditsQueueIsKept(string item)
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"productionOrders\":[{{\"action\":\"set_build_queue\",\"hex\":{ReplyFixture.Q(fixture.CodeA)},\"unitType\":\"{item}\",\"count\":1}}]}}", production: true)!;

        Assert.Equal(item, Assert.IsType<ProductionEntry.BuildOrder>(Assert.Single(reply.Production)).Item);
        Assert.Empty(reply.ProductionDrops);
    }

    [Fact]
    public void ARaiseAndARehireAreKeptAndARaiseWithoutACountIsDropped()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        string hex = ReplyFixture.Q(fixture.CodeA);

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"productionOrders\":[{{\"action\":\"raise_mercenaries\",\"hex\":{hex},\"unitType\":\"infantry\",\"count\":2}},{{\"action\":\"rehire_mercenary\",\"unitId\":\"h1-i1\"}},{{\"action\":\"raise_mercenaries\",\"hex\":{hex},\"unitType\":\"infantry\"}}]}}", production: true)!;

        Assert.IsType<ProductionEntry.RaiseMercenaries>(reply.Production[0]);
        Assert.IsType<ProductionEntry.Rehire>(reply.Production[1]);
        Assert.Single(reply.ProductionDrops);
    }

    [Fact]
    public void ADismissRowNeedsAUnitId()
    {
        ParsedReply reply = ReplyFixture.Create().Read("{\"strategy\":\"x\",\"orders\":[],\"productionOrders\":[{\"action\":\"dismiss_mercenary\",\"unitId\":\"h1-i1\"},{\"action\":\"dismiss_mercenary\"}]}", production: true)!;

        Assert.Equal("h1-i1", Assert.IsType<ProductionEntry.Dismiss>(Assert.Single(reply.Production)).Unit);
        Assert.Equal(["productionOrders[1]: dismiss_mercenary requires unitId."], reply.ProductionDrops);
    }

    [Fact]
    public void AnAirDropKeepsADestinationAndDropsARowWithNone()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"airDrops\":[{{\"unitId\":\"air-1\",\"destination\":{ReplyFixture.Q(fixture.CodeA)}}},{{\"unitId\":\"air-2\"}}]}}")!;

        UnitCellRow kept = Assert.Single(reply.AirDrops);
        Assert.Equal("air-1", kept.Unit);
        Assert.Equal(fixture.Codes.TryCell(fixture.CodeA), kept.Cell);
        Assert.Equal(AirDropInvalid, Assert.Single(reply.OtherDrops));
    }

    [Fact]
    public void AMissileLaunchWithARealCodeIsKept()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"hold\",\"orders\":[],\"missileLaunches\":[{{\"unitId\":\"a1-m1\",\"targetHexCode\":{ReplyFixture.Q(fixture.CodeA)}}}]}}")!;

        Assert.Equal("a1-m1", Assert.Single(reply.Missiles).Unit);
    }

    [Fact]
    public void AMissileLaunchWithABadCodeIsDropped()
    {
        ParsedReply reply = ReplyFixture.Create().Read("{\"strategy\":\"hold\",\"orders\":[],\"missileLaunches\":[{\"unitId\":\"a1-m1\",\"targetHexCode\":\"??\"}]}")!;

        Assert.Empty(reply.Missiles);
        Assert.Contains(MissileInvalid, reply.OtherDrops);
    }

    [Fact]
    public void GroupedMissileUnitsBecomeOneLaunchEach()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"hold\",\"orders\":[],\"missileLaunches\":[{{\"unitIds\":[\"a1-m1\",\"a1-m2\"],\"targetHexCode\":{ReplyFixture.Q(fixture.CodeA)}}}]}}")!;

        Assert.Equal(["a1-m1", "a1-m2"], reply.Missiles.Select(launch => launch.Unit));
    }

    [Fact]
    public void ALaunchDuringABattleIsDropped()
    {
        ParsedReply reply = ReplyFixture.Create().Read("{\"strategy\":\"hold\",\"orders\":[],\"missileLaunches\":[{\"unitId\":\"a1-m1\",\"targetHexCode\":\"AA\"}]}", tactical: true)!;

        Assert.Empty(reply.Missiles);
        Assert.Contains(MissileInBattle, reply.OtherDrops);
    }

    [Theory]
    [InlineData("null", false, 0)]
    [InlineData("[]", false, 0)]
    [InlineData("\"a2\"", true, 0)]
    [InlineData("[\"a2\",3]", true, 0)]
    [InlineData("[\"a2\",\"  \"]", true, 0)]
    [InlineData("[\" NONE \"]", false, 1)]
    [InlineData("[\"none\",\"None\"]", false, 1)]
    public void TheHeldFireListKeepsOrClearsOrIsRefused(string value, bool refused, int clears)
    {
        ParsedReply reply = ReplyFixture.Create().Read($"{{\"strategy\":\"x\",\"orders\":[],\"holdAutomaticFireAgainst\":{value}}}")!;

        Assert.Equal(refused, reply.OtherDrops.Contains(NotAList));
        Assert.Equal(clears, reply.HoldChoice is HoldChoice.Clear ? 1 : 0);
        Assert.False(reply.HoldChoice is HoldChoice.Replace);
    }

    [Fact]
    public void NoneWithASideCodeIsRefusedAndCodesAreDeduplicatedInOrder()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply mixed = fixture.Read("{\"strategy\":\"x\",\"orders\":[],\"holdAutomaticFireAgainst\":[\"none\",\"a2\"]}")!;
        ParsedReply codes = fixture.Read("{\"strategy\":\"x\",\"orders\":[],\"holdAutomaticFireAgainst\":[\" A3 \",\"h1\",\"a3\",\"H1\"]}")!;

        Assert.Null(mixed.HoldChoice);
        Assert.Equal("holdAutomaticFireAgainst dropped: \"none\" cannot be combined with side codes.", Assert.Single(mixed.OtherDrops));
        Assert.Equal(["a3", "h1"], Assert.IsType<HoldChoice.Replace>(codes.HoldChoice).SideCodes);
    }

    [Fact]
    public void AnUnknownStandingOrderTypeIsReadAsARowForTheApplyStep()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[{{\"action\":\"assign_order\",\"unitId\":{ReplyFixture.Q(fixture.Own.Id.ToString())},\"order\":{{\"type\":\"hold\"}}}}]}}")!;

        Assert.IsType<OrderEntry.AssignOrder>(Assert.Single(reply.Orders));
    }

    [Fact]
    public void AMixedKeptAndDroppedMoveLeavesOneKeptRow()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"mixed\",\"orders\":[{{\"action\":\"explicit_move\",\"unitId\":\"a\",\"destination\":{ReplyFixture.Q(fixture.CodeA)}}},{{\"action\":\"explicit_move\",\"unitId\":\"b\"}}]}}")!;

        Assert.Single(reply.Orders.OfType<OrderEntry.ExplicitMove>());
        Assert.Single(reply.Orders.OfType<OrderEntry.Dropped>());
    }
}
