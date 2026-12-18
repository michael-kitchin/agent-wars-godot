using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests of the sentence that names the units a battle destroyed.</summary>
/// <remarks>
/// <para>Purpose: Ports the five cases of the reference's <c>destroyedInBattleLine.test.ts</c>.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DestroyedInBattleLineTests
{
    /// <summary>The human's side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>HUMAN_SEAT_ID</c> in the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Owner Human = Owner.Of(new SeatId(1));

    /// <summary>The opposing side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>opponent</c> in the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Owner Opponent = Owner.Of(new SeatId(2));

    /// <summary>Builds one destroyed parent.</summary>
    /// <remarks>
    /// <para>Purpose: The cases share the fields the formatter does not read.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A parent with the given owner, type, name and hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">A number that makes the id unique.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="type">The type.</param>
    /// <param name="name">The name.</param>
    /// <param name="hex">The hex.</param>
    private static DestroyedBattleParent Parent(int number, Owner owner, UnitType type, string name, HexCell hex)
    {
        var unit = new MatchUnit(new UnitId(new SideCode(owner.Seat is { Number: 1 } ? SeatKind.Human : SeatKind.Ai, owner.Seat?.Number ?? 1), type, number), owner, hex, new UnitOrigin(hex, null, AgentWars.Core.Terrain.TerrainKind.Plains, false), name.Length);
        return new DestroyedBattleParent(unit, name);
    }

    /// <summary>Builds a run of parents of one type.</summary>
    /// <remarks>
    /// <para>Purpose: Several cases list a number of parents of a type.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: One parent for each name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">The first unit number.</param>
    /// <param name="type">The type.</param>
    /// <param name="names">The names.</param>
    private static IEnumerable<DestroyedBattleParent> Run(int first, UnitType type, params string[] names) =>
        names.Select((name, index) => Parent(first + index, Human, type, name, default));

    /// <summary>One named infantry and six armor collapse only the armor.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The infantry by name and the armor as a count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneNamedInfantryAndSixArmorCollapseOnlyTheArmor() =>
        Assert.Equal("III Infantry, 6x Armored destroyed in battle.", DestroyedInBattleLine.Format([.. Run(1, UnitType.Infantry, "III Infantry"), .. Run(10, UnitType.Armor, "0 Armored", "1 Armored", "2 Armored", "3 Armored", "4 Armored", "5 Armored")]));

    /// <summary>Two collapsed types keep naval before infantry.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Naval first, both with the x.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoCollapsedTypesKeepNavalBeforeInfantryAndBothUseTheX() =>
        Assert.Equal("4x Naval, 4x Infantry destroyed in battle.", DestroyedInBattleLine.Format([.. Run(1, UnitType.Infantry, "I Infantry", "II Infantry", "III Infantry", "IV Infantry"), .. Run(10, UnitType.Naval, "I Fleet", "II Fleet", "III Fleet", "IV Fleet")]));

    /// <summary>Four infantry collapse and three stay named.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A count for four, names for three.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FourInfantryCollapseAndThreeInfantryStayNamed()
    {
        DestroyedBattleParent[] four = [.. Run(1, UnitType.Infantry, "I Infantry", "II Infantry", "III Infantry", "IV Infantry")];
        Assert.Equal("4x Infantry destroyed in battle.", DestroyedInBattleLine.Format(four));
        Assert.Equal("I Infantry, II Infantry, III Infantry destroyed in battle.", DestroyedInBattleLine.Format(four[..3]));
    }

    /// <summary>An empty list formats as an empty string.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fourth case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: An empty string.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyListFormatsAsAnEmptyString() => Assert.Equal(string.Empty, DestroyedInBattleLine.Format([]));

    /// <summary>All sides keeps every parent, and a seat keeps its own and enemies on visible hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fifth case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Every parent with no viewer, and the visible ones for a seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AllSidesKeepsEveryParentAndASeatKeepsItsOwnAndEnemiesOnVisibleHexes()
    {
        HexCell hidden = HexCell.Parse("81007ffffffffff");
        HexCell visible = HexCell.Parse("81113ffffffffff");
        DestroyedBattleParent own = Parent(1, Human, UnitType.Infantry, "I Infantry", hidden);
        DestroyedBattleParent seen = Parent(2, Opponent, UnitType.Armor, "I Armored", visible);
        DestroyedBattleParent unseen = Parent(3, Opponent, UnitType.Naval, "I Naval", hidden);
        Assert.Equal([own.Id, seen.Id, unseen.Id], DestroyedInBattleLine.Visible([own, seen, unseen], null, new HashSet<HexCell>()).Select(row => row.Id));
        Assert.Equal([own.Id, seen.Id], DestroyedInBattleLine.Visible([own, seen, unseen], new SeatId(1), new HashSet<HexCell> { visible }).Select(row => row.Id));
    }

    /// <summary>The sentence from the facts a client holds equals the sentence from the parents.</summary>
    /// <remarks>
    /// <para>Purpose: The client writes the line from <see cref="DestroyedBattleUnit"/> rows, and it must read as the host's own.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Equal sentences and owner groups for the same units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSentenceFromClientFactsEqualsTheSentenceFromParents()
    {
        DestroyedBattleParent[] parents = [.. Run(1, UnitType.Infantry, "III Infantry"), .. Run(10, UnitType.Armor, "0 Armored", "1 Armored", "2 Armored", "3 Armored"), Parent(30, Opponent, UnitType.Naval, "Cruiser", default)];
        DestroyedBattleUnit[] facts = [.. parents.Select(parent => new DestroyedBattleUnit(parent.Id, parent.Owner, parent.Unit.Type, parent.DisplayName))];

        Assert.Equal(DestroyedInBattleLine.ByOwner(parents), DestroyedInBattleLine.ByOwner(facts));
        Assert.Empty(DestroyedInBattleLine.ByOwner(Array.Empty<DestroyedBattleUnit>()));
    }
}
