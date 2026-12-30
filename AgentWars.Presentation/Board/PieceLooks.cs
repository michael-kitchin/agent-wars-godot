using AgentWars.Core.State;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>Works out how a piece looks for a pile, a last-seen group or a unit's owner.</summary>
/// <remarks>
/// <para>Purpose: One place for the colors, symbol, count and fade of a piece, for the unit layer and for lost pieces.</para>
/// <para>When to use: When a piece is set.</para>
/// <para>Expected outcome: A <see cref="PieceLook"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PieceLooks
{
    /// <summary>The body of a pile of several owners.</summary>
    public static readonly RgbColor MixedBody = RgbColor.FromHex("B0B0B0");

    /// <summary>The rings and symbol of a pile of several owners.</summary>
    public static readonly RgbColor MixedTrim = RgbColor.FromHex("222222");

    /// <summary>Gives the look of a pile.</summary>
    /// <remarks>
    /// <para>Purpose: A pile of one owner takes that owner's colors. A pile of several owners is gray with dark trim, and counts every unit shown, units aboard included.</para>
    /// <para>When to use: When a pile is placed.</para>
    /// <para>Expected outcome: The pile's look.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board, which says which owners are mirrored.</param>
    /// <param name="pile">The pile.</param>
    /// <param name="alpha">How opaque it is.</param>
    public static PieceLook OfPile(IUnitBoard board, UnitPile pile, float alpha)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(pile);
        string symbol = pile.Units.Select(unit => unit.Type).Distinct().Skip(1).Any() ? UnitPictureNames.Mixed : UnitPictureNames.Of(pile.TopType);
        bool hired = pile.Units.Any(unit => unit.IsMercenary);
        PieceLook look = pile.IsMixed
            ? Mixed(symbol, alpha, pile.Count, hired)
            : OfOwner(board, pile.TopOwner, symbol, alpha, pile.Count, hired);
        return look with { Damage = PileDamage.Of(pile.Units) };
    }

    /// <summary>Gives the look of one owner's piece.</summary>
    /// <remarks>
    /// <para>Purpose: A seat's map color with cream trim, or Neutral's near black with light gray trim.</para>
    /// <para>When to use: By <see cref="OfPile"/>, for last-seen groups and for lost pieces.</para>
    /// <para>Expected outcome: The look.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="symbol">The symbol's picture name.</param>
    /// <param name="alpha">How opaque it is.</param>
    /// <param name="count">How many units the piece stands for.</param>
    /// <param name="hired">Whether a unit of it was hired.</param>
    public static PieceLook OfOwner(IUnitBoard board, Owner owner, string symbol, float alpha, int count, bool hired)
    {
        ArgumentNullException.ThrowIfNull(board);
        SeatColors colors = SeatPalettes.Of(owner);
        RgbColor trim = owner.Seat is null ? colors.Text : PieceColors.Cream;
        return new PieceLook { Body = colors.Map, Trim = trim, Symbol = symbol, Mirror = Mirrors(board, owner, symbol), Alpha = alpha, Count = count, Hired = hired };
    }

    /// <summary>Gives the look of a last-seen group.</summary>
    /// <remarks>
    /// <para>Purpose: A group uses the mixed symbol when its types differ and the gray body when its owners do, at its fade.</para>
    /// <para>When to use: For each last-seen group.</para>
    /// <para>Expected outcome: The look, with no marker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="group">The group.</param>
    public static PieceLook OfGroup(IUnitBoard board, LastSeenGroup group)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(group);
        string symbol = group.Units.Select(intel => intel.Unit.Type).Distinct().Skip(1).Any() ? UnitPictureNames.Mixed : UnitPictureNames.Of(group.Units[0].Unit.Type);
        float alpha = (float)group.Opacity;
        return group.Units.Select(intel => intel.Owner).Distinct().Skip(1).Any()
            ? Mixed(symbol, alpha, group.Units.Length, false)
            : OfOwner(board, group.Units[0].Owner, symbol, alpha, group.Units.Length, false);
    }

    /// <summary>The look of a pile of several owners.</summary>
    private static PieceLook Mixed(string symbol, float alpha, int count, bool hired) =>
        new() { Body = MixedBody, Trim = MixedTrim, Symbol = symbol, Mirror = false, Alpha = alpha, Count = count, Hired = hired };

    /// <summary>Whether an owner's symbol faces the other way. The mixed symbol is the same both ways.</summary>
    private static bool Mirrors(IUnitBoard board, Owner owner, string symbol) =>
        board.IsMirrored(owner) && !string.Equals(symbol, UnitPictureNames.Mixed, StringComparison.Ordinal);
}
