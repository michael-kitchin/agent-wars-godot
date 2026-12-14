using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Tests how dice are grouped into chips and timed.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>combatDiceChips.test.ts</c> that apply here.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DiceChipsTests
{
    /// <summary>The hex of the dice.</summary>
    private static readonly HexCell Hex = HexCell.Parse("831f25fffffffff");

    /// <summary>Another hex.</summary>
    private static readonly HexCell Other = HexCell.Parse("831f24fffffffff");

    /// <summary>Makes a die.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A die.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <param name="seat">The roller's seat, or 0 for Neutral.</param>
    /// <param name="unit">The roller's type.</param>
    /// <param name="face">The face.</param>
    /// <param name="threshold">The hit number.</param>
    /// <param name="cell">The hex.</param>
    private static DieRoll Die(DieRollKind kind, int seat, UnitType unit, double face, int threshold, HexCell cell) => new()
    {
        Kind = kind,
        Owner = seat == 0 ? Owner.Neutral : Owner.Of(new SeatId(seat)),
        Unit = unit,
        Defense = null,
        Threshold = threshold,
        Face = face,
        Cell = cell,
    };

    /// <summary>Dice of one key share a row and show faces up to three.</summary>
    /// <remarks>
    /// <para>Purpose: A row of three or fewer dice lists its faces in ascending order, and a face at or below the hit number is a hit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One row of three faces and two hits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SmallRowsKeepTheirFaces()
    {
        DieRoll[] dice = [.. new double[] { 5, 2, 3 }.Select(face => Die(DieRollKind.Ranged, 1, UnitType.Armor, face, 3, Hex))];
        DiceChip chip = Assert.Single(DiceChips.Build(dice, new SeatId(1)));
        DiceChipRow row = Assert.Single(chip.Rows);
        Assert.Equal(DiceTag.Atk, row.Tag);
        Assert.Equal([2d, 3d, 5d], row.Faces);
        Assert.Equal((3, 2), (row.RollCount, row.HitCount));
    }

    /// <summary>A row of more than three dice shows a tally.</summary>
    /// <remarks>
    /// <para>Purpose: The faces are left out and only the counts remain.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Five rolls, two hits and no faces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LargeRowsShowATally()
    {
        DieRoll[] dice = [.. new double[] { 1, 2, 4, 5, 6 }.Select(face => Die(DieRollKind.Melee, 1, UnitType.Infantry, face, 3, Hex))];
        DiceChipRow row = Assert.Single(Assert.Single(DiceChips.Build(dice, null)).Rows);
        Assert.Empty(row.Faces);
        Assert.Equal((5, 2), (row.RollCount, row.HitCount));
    }

    /// <summary>Rows follow kind, then the viewer first, then Neutral last.</summary>
    /// <remarks>
    /// <para>Purpose: Attacks come before return fire, defense and anti-air, and the viewer's seat leads each kind.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: ATK rows of seat 3, seat 1 and Neutral, then RET, DEF and AA.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RowsFollowKindThenSeatOrder()
    {
        DieRoll[] dice =
        [
            Die(DieRollKind.AntiAir, 2, UnitType.Infantry, 1, 3, Hex),
            Die(DieRollKind.MeleeDefense, 1, UnitType.Infantry, 1, 3, Hex),
            Die(DieRollKind.Melee, 0, UnitType.Infantry, 1, 3, Hex),
            Die(DieRollKind.Melee, 1, UnitType.Infantry, 1, 3, Hex),
            Die(DieRollKind.Melee, 3, UnitType.Infantry, 1, 3, Hex),
        ];
        DiceChip chip = Assert.Single(DiceChips.Build(dice, new SeatId(3)));
        Assert.Equal(3, chip.Rows.Length);
        Assert.Equal(2, chip.HiddenRowCount);
        Assert.Equal([3, 1, 0], chip.Rows.Select(row => row.Owner?.Seat?.Number ?? 0));
    }

    /// <summary>A chip shows at most four lines.</summary>
    /// <remarks>
    /// <para>Purpose: With more rows, three are shown and the rest are counted.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Three rows and a hidden count of two for five rows, and all four rows for four.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChipHoldsFourLines()
    {
        DieRoll[] five = [.. Enumerable.Range(1, 5).Select(seat => Die(DieRollKind.Ranged, seat, UnitType.Armor, 1, 3, Hex))];
        DiceChip cut = Assert.Single(DiceChips.Build(five, null));
        Assert.Equal((3, 2), (cut.Rows.Length, cut.HiddenRowCount));
        DiceChip whole = Assert.Single(DiceChips.Build(five.Take(4), null));
        Assert.Equal((4, 0), (whole.Rows.Length, whole.HiddenRowCount));
    }

    /// <summary>Each hex gets its own chip, in the order the hexes first appear.</summary>
    /// <remarks>
    /// <para>Purpose: A chip follows one hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two chips, for the two hexes in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachHexHasAChip()
    {
        DieRoll[] dice = [Die(DieRollKind.Ranged, 1, UnitType.Armor, 1, 3, Other), Die(DieRollKind.Ranged, 1, UnitType.Armor, 1, 3, Hex)];
        Assert.Equal([Other, Hex], DiceChips.Build(dice, null).Select(chip => chip.Cell));
    }

    /// <summary>The window lasts twice the beat, with a fade in and a fade out.</summary>
    /// <remarks>
    /// <para>Purpose: A chip outlasts its beat and never pops.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A window from 1,000 to 4,000 for a beat from 1,000 to 2,500, zero outside it, and full opacity in the middle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWindowFadesInAndOut()
    {
        (double start, double end) = DiceChips.WindowOf(1000, 2500);
        Assert.Equal((1000d, 4000d), (start, end));
        Assert.Equal(0, DiceChips.Opacity(999, start, end));
        Assert.Equal(0, DiceChips.Opacity(4000, start, end));
        Assert.Equal(0.5, DiceChips.Opacity(1000 + (DiceChips.FadeInMs / 2), start, end), 6);
        Assert.Equal(1, DiceChips.Opacity(2500, start, end));
        Assert.True(DiceChips.Opacity(3900, start, end) < 0.5);
        Assert.Equal((1000d, 900d), DiceChips.WindowOf(1000, 900));
    }
}
