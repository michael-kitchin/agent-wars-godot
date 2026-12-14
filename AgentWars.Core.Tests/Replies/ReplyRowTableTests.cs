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
    /// <summary>The drop reason for an air drop row that has no usable unit or destination.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the air drop tests so they compare against one text.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The reason text of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string AirDropInvalid = "airDrops entry dropped: requires unitId and valid destination hex code.";
    /// <summary>The drop reason for a missile launch row that has no usable unit or target code.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the missile tests so they compare against one text.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The reason text of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string MissileInvalid = "missileLaunches entry dropped: requires unitId and a valid targetHexCode.";
    /// <summary>The drop reason for missile launches in a battle reply.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the missile tests so they compare against one text.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The reason text of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string MissileInBattle = "missileLaunches dropped: missiles cannot launch during a battle.";
    /// <summary>The drop reason for a held fire list that is not a list of side codes.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the held fire tests so they compare against one text.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The reason text of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string NotAList = "holdAutomaticFireAgainst dropped: expected a list of side codes.";

    /// <summary>Two valid set_build_queue rows are both kept.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the normal case of the production reader.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The reply holds two production rows and no production drops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoBuildQueuesAreKeptWithNoDrops()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"productionOrders\":[{{\"action\":\"set_build_queue\",\"hex\":{ReplyFixture.Q(fixture.CodeA)},\"unitType\":\"infantry\",\"count\":3}},{{\"action\":\"set_build_queue\",\"hex\":{ReplyFixture.Q(fixture.CodeB)},\"unitType\":\"air\",\"count\":2}}]}}", production: true)!;

        Assert.Equal(2, reply.Production.Length);
        Assert.Empty(reply.ProductionDrops);
    }

    /// <summary>A queue count of 0 or 100 is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the allowed count range of 1 to 99.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No production row is kept and both rows give a drop reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACountOfZeroOrOver99IsRefused()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        string hex = ReplyFixture.Q(fixture.CodeA);

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"productionOrders\":[{{\"action\":\"set_build_queue\",\"hex\":{hex},\"unitType\":\"infantry\",\"count\":0}},{{\"action\":\"set_build_queue\",\"hex\":{hex},\"unitType\":\"naval\",\"count\":100}}]}}", production: true)!;

        Assert.Empty(reply.Production);
        Assert.Equal(2, reply.ProductionDrops.Length);
    }

    /// <summary>A set_build_queue row for fortification or credits is kept as a build order for that item.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the two non-unit queue items pass the reader.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The one production row is a build order with the item of the case and nothing is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The queue item name written in the unitType field: fortification or credits.</param>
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

    /// <summary>Raise and rehire mercenary rows are kept, and a raise without a count is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the mercenary rows of the production list.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The rows read as a raise and a rehire in order, and one drop reason remains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A dismiss_mercenary row is kept with its unit and one without a unit is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the unit id check of dismissals.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One dismissal is kept for h1-i1 and the numbered reason says that dismiss_mercenary requires a unitId.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADismissRowNeedsAUnitId()
    {
        ParsedReply reply = ReplyFixture.Create().Read("{\"strategy\":\"x\",\"orders\":[],\"productionOrders\":[{\"action\":\"dismiss_mercenary\",\"unitId\":\"h1-i1\"},{\"action\":\"dismiss_mercenary\"}]}", production: true)!;

        Assert.Equal("h1-i1", Assert.IsType<ProductionEntry.Dismiss>(Assert.Single(reply.Production)).Unit);
        Assert.Equal(["productionOrders[1]: dismiss_mercenary requires unitId."], reply.ProductionDrops);
    }

    /// <summary>An air drop row with a destination code is kept as a unit and a cell, and one without is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the air drop rows, which sit outside the production list.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One drop is kept with the cell of the code, and the other drop reason is the shared air drop one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A missile launch aimed at a real hex code is kept.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the normal missile row.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One launch is kept for unit a1-m1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileLaunchWithARealCodeIsKept()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"hold\",\"orders\":[],\"missileLaunches\":[{{\"unitId\":\"a1-m1\",\"targetHexCode\":{ReplyFixture.Q(fixture.CodeA)}}}]}}")!;

        Assert.Equal("a1-m1", Assert.Single(reply.Missiles).Unit);
    }

    /// <summary>A missile launch aimed at a code that is not on the map is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the target check of missile rows.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No launch is kept and the invalid missile reason is given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileLaunchWithABadCodeIsDropped()
    {
        ParsedReply reply = ReplyFixture.Create().Read("{\"strategy\":\"hold\",\"orders\":[],\"missileLaunches\":[{\"unitId\":\"a1-m1\",\"targetHexCode\":\"??\"}]}")!;

        Assert.Empty(reply.Missiles);
        Assert.Contains(MissileInvalid, reply.OtherDrops);
    }

    /// <summary>A missile row with two unit ids becomes two launches.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the grouped form for missile rows.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The launches name a1-m1 and a1-m2 in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GroupedMissileUnitsBecomeOneLaunchEach()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"hold\",\"orders\":[],\"missileLaunches\":[{{\"unitIds\":[\"a1-m1\",\"a1-m2\"],\"targetHexCode\":{ReplyFixture.Q(fixture.CodeA)}}}]}}")!;

        Assert.Equal(["a1-m1", "a1-m2"], reply.Missiles.Select(launch => launch.Unit));
    }

    /// <summary>In a tactical reply a missile launch is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the battle rule for missiles at the row level.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No launch is kept and the battle reason is given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaunchDuringABattleIsDropped()
    {
        ParsedReply reply = ReplyFixture.Create().Read("{\"strategy\":\"hold\",\"orders\":[],\"missileLaunches\":[{\"unitId\":\"a1-m1\",\"targetHexCode\":\"AA\"}]}", tactical: true)!;

        Assert.Empty(reply.Missiles);
        Assert.Contains(MissileInBattle, reply.OtherDrops);
    }

    /// <summary>Reads one value of holdAutomaticFireAgainst and checks whether it is refused, clears the list or replaces it.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the null, empty, text, mixed, blank and none forms of the held fire field.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The not-a-list reason is given exactly when the case says it is refused, none clears the list, and no case replaces it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The JSON text placed after holdAutomaticFireAgainst.</param>
    /// <param name="refused">Whether the not-a-list reason is expected.</param>
    /// <param name="clears">1 when the reply must clear the held fire list, otherwise 0.</param>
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

    /// <summary>None combined with a side code is refused, and a list of codes is lowercased, trimmed and deduplicated in order.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the held fire choice for real side codes.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The mixed list gives no choice and the cannot-be-combined reason, and the code list becomes a replace choice with a3 then h1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>An assign_order row with an order type the reader does not know is still read as a row.</summary>
    /// <remarks>
    /// <para>Purpose: The type is checked when the order is applied, not when the reply is read.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The one order is an assign order row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownStandingOrderTypeIsReadAsARowForTheApplyStep()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[{{\"action\":\"assign_order\",\"unitId\":{ReplyFixture.Q(fixture.Own.Id.ToString())},\"order\":{{\"type\":\"hold\"}}}}]}}")!;

        Assert.IsType<OrderEntry.AssignOrder>(Assert.Single(reply.Orders));
    }

    /// <summary>A reply with one valid and one incomplete move keeps the first and drops the second.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that one bad row does not discard the good ones.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The orders hold one explicit move and one dropped entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMixedKeptAndDroppedMoveLeavesOneKeptRow()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"mixed\",\"orders\":[{{\"action\":\"explicit_move\",\"unitId\":\"a\",\"destination\":{ReplyFixture.Q(fixture.CodeA)}}},{{\"action\":\"explicit_move\",\"unitId\":\"b\"}}]}}")!;

        Assert.Single(reply.Orders.OfType<OrderEntry.ExplicitMove>());
        Assert.Single(reply.Orders.OfType<OrderEntry.Dropped>());
    }
}
