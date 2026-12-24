using AgentWars.Core.State;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;

namespace AgentWars.Godot.Terrain;

/// <summary>Works out how a coin looks for a pile, a last-seen group or a unit's owner.</summary>
/// <remarks>
/// <para>Purpose: One place for the colors, symbol, count and fade of a coin, for the unit layer and for lost coins.</para>
/// <para>When to use: When a stack is set.</para>
/// <para>Expected outcome: A <see cref="CoinLook"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CoinLooks
{
    /// <summary>The white of a seat's rim and glyph.</summary>
    private static readonly RgbColor RimWhite = new(255, 255, 255);

    /// <summary>The gray body of a pile of several owners.</summary>
    private static readonly RgbColor MixedBody = RgbColor.FromHex("B0B0B0");

    /// <summary>The dark glyph of a pile of several owners.</summary>
    private static readonly RgbColor MixedGlyph = RgbColor.FromHex("222222");

    /// <summary>Gives the look of a pile's coins.</summary>
    /// <remarks>
    /// <para>Purpose: A pile of one owner takes that owner's map color with a white rim. A pile of several owners is gray with a dark symbol. A pile of more than one unit shows two coins.</para>
    /// <para>When to use: When a pile is placed.</para>
    /// <para>Expected outcome: The colors, symbol, mirroring and counts of the pile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board, which says which owners are mirrored.</param>
    /// <param name="pile">The pile.</param>
    /// <param name="alpha">How solid it is.</param>
    public static CoinLook OfPile(IUnitBoard board, UnitPile pile, float alpha)
    {
        string symbol = pile.Units.Select(unit => unit.Type).Distinct().Skip(1).Any() ? "mixed" : UnitCoinKit.NameOf(pile.TopType);
        bool hired = pile.Units.Any(unit => unit.IsMercenary);
        int coins = Math.Min(pile.Count, CoinStack.MaxCoins);
        if (pile.IsMixed)
        {
            return new CoinLook { Body = MixedBody, Rim = RimWhite, Symbol = symbol, Glyph = MixedGlyph, Mirror = false, Alpha = alpha, Coins = coins, Count = pile.Count, Hired = hired };
        }

        return OfOwner(board, pile.TopOwner, symbol, alpha, coins, pile.Count, hired);
    }

    /// <summary>Gives the look of the coins of one owner.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's map color with a white rim, or Neutral's near black with a light gray rim and glyph.</para>
    /// <para>When to use: By <see cref="OfPile"/> and for last-seen markers.</para>
    /// <para>Expected outcome: A coin look.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="symbol">The symbol's picture name.</param>
    /// <param name="alpha">How solid it is.</param>
    /// <param name="coins">How many coins to draw.</param>
    /// <param name="count">How many units the coin stands for.</param>
    /// <param name="hired">Whether a unit of the pile was hired.</param>
    public static CoinLook OfOwner(IUnitBoard board, Owner owner, string symbol, float alpha, int coins, int count, bool hired)
    {
        SeatColors colors = SeatPalettes.Of(owner);
        bool neutral = owner.Seat is null;
        return new CoinLook { Body = colors.Map, Rim = neutral ? colors.Text : RimWhite, Symbol = symbol, Glyph = neutral ? colors.Text : RimWhite, Mirror = board.IsMirrored(owner), Alpha = alpha, Coins = coins, Count = count, Hired = hired };
    }

    /// <summary>Gives the look of a last-seen group.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's stale marker uses the mixed symbol when the types differ and the mixed fill when the owners do.</para>
    /// <para>When to use: By <see cref="PlaceLastSeen"/>.</para>
    /// <para>Expected outcome: A look at the group's fade.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="group">The group.</param>
    public static CoinLook OfGroup(IUnitBoard board, LastSeenGroup group)
    {
        string symbol = group.Units.Select(intel => intel.Unit.Type).Distinct().Skip(1).Any() ? "mixed" : UnitCoinKit.NameOf(group.Units[0].Unit.Type);
        float alpha = (float)group.Opacity;
        if (group.Units.Select(intel => intel.Owner).Distinct().Skip(1).Any())
        {
            return new CoinLook { Body = MixedBody, Rim = RimWhite, Symbol = symbol, Glyph = MixedGlyph, Mirror = false, Alpha = alpha, Coins = 1, Count = group.Units.Length, Hired = false };
        }

        return OfOwner(board, group.Units[0].Owner, symbol, alpha, 1, group.Units.Length, false);
    }
}
