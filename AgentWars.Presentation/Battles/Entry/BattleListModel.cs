using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Battles.Entry;

/// <summary>One side that the offer names, as plain facts.</summary>
/// <remarks>
/// <para>Purpose: <c>AgentWars.Presentation</c> does not reference the host, so the client copies the offer into these facts.</para>
/// <para>When to use: When a battle offer arrives.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The side's display name, as the rest of the client shows it.</param>
/// <param name="Units">The summary of its units in the hex, taken from the offer only.</param>
/// <param name="Owner">The owner, for the colored dot, or null when none was found.</param>
public sealed record OfferSide(string Name, string Units, Owner? Owner)
{
    /// <summary>Whether the side is the Neutral garrison.</summary>
    /// <remarks>
    /// <para>Purpose: A garrison reads ", defends in place".</para>
    /// <para>When to use: When the row is worded.</para>
    /// <para>Expected outcome: True for Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsNeutral => Owner == AgentWars.Core.State.Owner.Neutral;
}

/// <summary>One offered hex, as plain facts.</summary>
/// <remarks>
/// <para>Purpose: Rows of the offer and of its world-map part have the same shape.</para>
/// <para>When to use: When a battle offer arrives.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Hex">The strategic hex.</param>
/// <param name="Yours">The summary of the player's units there, or null when the player has none.</param>
/// <param name="Others">The other sides, seats first and Neutral last, in the order of the offer.</param>
public sealed record OfferHex(HexCell Hex, string? Yours, ImmutableArray<OfferSide> Others);

/// <summary>One row of the battles list.</summary>
/// <remarks>
/// <para>Purpose: Everything the dialog draws for a hex that can be fought.</para>
/// <para>When to use: Built by <see cref="BattleListModel.Of"/>.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Hex">The strategic hex.</param>
/// <param name="Code">The hex's code in parentheses.</param>
/// <param name="Yours">The player's summary, or a dash.</param>
/// <param name="Enemy">The enemy's name, or a dash.</param>
/// <param name="EnemySummary">The enemy's summary, or a dash, with ", defends in place" for Neutral.</param>
/// <param name="EnemyOwner">The enemy's owner for the dot, or null.</param>
public sealed record BattleListRow(HexCell Hex, string Code, string Yours, string Enemy, string EnemySummary, Owner? EnemyOwner)
{
    /// <summary>The hex's tip, as the map shows it when the pointer rests on the hex, or null when none was given.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second column holds the hex tooltip of the strategic hex. The dialog writes it in place of the code.</para>
    /// <para>When to use: Read by the list dialog.</para>
    /// <para>Expected outcome: The tip of the hex, or null, which leaves the code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TipText? Tip { get; init; }
}

/// <summary>One line of the world-map part of the list.</summary>
/// <remarks>
/// <para>Purpose: A contested hex that cannot be fought still gets named.</para>
/// <para>When to use: Built by <see cref="BattleListModel.Of"/>.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Code">The hex's code in parentheses.</param>
/// <param name="Sides">Who meets there, in order.</param>
public sealed record WorldMapLine(string Code, ImmutableArray<WorldMapSide> Sides)
{
    /// <summary>Gets the line without its dots.</summary>
    /// <remarks>
    /// <para>Purpose: The whole sentence in one piece.</para>
    /// <para>When to use: Where the line is read as text.</para>
    /// <para>Expected outcome: For example "Three sides: you, Borea, Cinder".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Text => string.Concat(Sides.Select(side => side.Before + side.Name));
}

/// <summary>One side of a world-map line.</summary>
/// <remarks>
/// <para>Purpose: The reference draws a dot in the owner's color between the words before a side and its name.</para>
/// <para>When to use: In <see cref="WorldMapLine.Sides"/>.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Before">The words before the dot, such as " vs ", or empty.</param>
/// <param name="Name">The side's display name.</param>
/// <param name="Owner">The owner for the dot, or null when none was found.</param>
public sealed record WorldMapSide(string Before, string Name, Owner? Owner);

/// <summary>The model of the Tactical Battles list.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>meleeInterceptModal.ts</c>: the title with the number of offered hexes, the intro, one row for each offered hex, and below them "Resolve on the world map this turn" when the offer has hexes that cannot be fought. Texts, order and tips are the reference's. Fight stays disabled until a row is picked, which the dialog tracks.</para>
/// <para>When to use: When a battle offer arrives.</para>
/// <para>Expected outcome: A model with no world-map part when that list is empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">"Tactical Battles (N)".</param>
/// <param name="Intro">The sentence under the title.</param>
/// <param name="Rows">The rows.</param>
/// <param name="WorldMapHeading">The heading of the world-map part, or null when it is empty.</param>
/// <param name="WorldMap">The lines of the world-map part.</param>
public sealed record BattleListModel(string Title, string Intro, ImmutableArray<BattleListRow> Rows, string? WorldMapHeading, ImmutableArray<WorldMapLine> WorldMap)
{
    /// <summary>The sentence under the title.</summary>
    public const string IntroText = "Choose one battle to fight. The others resolve on the world map.";

    /// <summary>The heading of the world-map part.</summary>
    public const string WorldHeading = "Resolve on the world map this turn";

    /// <summary>The dash for an empty cell.</summary>
    public const string Dash = "—";

    /// <summary>Builds the model.</summary>
    /// <remarks>
    /// <para>Purpose: Words the rows and the world-map lines. The player and two or more others read "Three sides: you, {A}, {B}"; the player and one other, whose battle could not be placed, "{own name} vs {B}"; only other sides "{A} vs {B}", joined with " vs " for more than two.</para>
    /// <para>When to use: When a battle offer arrives.</para>
    /// <para>Expected outcome: The model.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null function.</para>
    /// </remarks>
    /// <param name="offered">The hexes that can be fought.</param>
    /// <param name="worldMapOnly">The hexes that resolve on the world map.</param>
    /// <param name="code">Gives the code of a hex, without parentheses.</param>
    /// <param name="own">The player's own side. Its units are not read, because each hex holds its own summary.</param>
    /// <param name="tip">Gives the tip of a hex, or null for no tips.</param>
    public static BattleListModel Of(ImmutableArray<OfferHex> offered, ImmutableArray<OfferHex> worldMapOnly, Func<HexCell, string> code, OfferSide own, Func<HexCell, TipText?>? tip = null)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(own);
        offered = offered.IsDefault ? [] : offered;
        worldMapOnly = worldMapOnly.IsDefault ? [] : worldMapOnly;
        ImmutableArray<BattleListRow> rows =
        [
            .. offered.Select(hex =>
            {
                OfferSide? enemy = hex.Others.IsDefaultOrEmpty ? null : hex.Others[0];
                string summary = enemy is null || enemy.Units.Length == 0 ? Dash : enemy.IsNeutral ? enemy.Units + ", defends in place" : enemy.Units;
                return new BattleListRow(hex.Hex, "(" + code(hex.Hex) + ")", string.IsNullOrEmpty(hex.Yours) ? Dash : hex.Yours, enemy?.Name ?? Dash, summary, enemy?.Owner) { Tip = tip?.Invoke(hex.Hex) };
            }),
        ];
        ImmutableArray<WorldMapLine> world = [.. worldMapOnly.Select(hex => new WorldMapLine("(" + code(hex.Hex) + ")", Parties(hex, own)))];
        return new BattleListModel($"Tactical Battles ({offered.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)})", IntroText, rows, world.IsEmpty ? null : WorldHeading, world);
    }

    /// <summary>Names one offered side as the rest of the client does.</summary>
    /// <remarks>
    /// <para>Purpose: The offer names a side by its home's display name and holds no owner, so the owner for the colored dot is found by matching that name with the homes of the view's seats. "Neutral" is the garrison. The name shown is the client's own name for that side, a nickname included.</para>
    /// <para>When to use: For each party of an offered hex.</para>
    /// <para>Expected outcome: The side, with no owner and the offered name when no seat has that home name.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map, which holds the homes.</param>
    /// <param name="view">The view that lists the seats.</param>
    /// <param name="offeredName">The name in the offer.</param>
    /// <param name="units">The summary in the offer.</param>
    public static OfferSide SideOf(AgentWars.Core.Maps.GameMap map, AgentWars.Core.Views.MatchView view, string offeredName, string units)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(offeredName);
        if (string.Equals(offeredName, Board.SideNames.NeutralName, StringComparison.Ordinal))
        {
            return new OfferSide(offeredName, units, Owner.Neutral);
        }

        foreach (AgentWars.Core.Views.SeatSummary seat in view.Seats)
        {
            AgentWars.Core.Maps.HomeRegion? home = map.Homes.FirstOrDefault(candidate => string.Equals(candidate.Id, seat.HomeId, StringComparison.Ordinal));
            if (home is not null && string.Equals(home.DisplayName, offeredName, StringComparison.Ordinal))
            {
                return new OfferSide(Board.SideNames.Of(map, seat), units, Owner.Of(seat.Id));
            }
        }

        return new OfferSide(offeredName, units, null);
    }

    /// <summary>Gives the sides of a world-map line with the words between them.</summary>
    /// <param name="hex">The hex.</param>
    /// <param name="own">The player's own side.</param>
    private static ImmutableArray<WorldMapSide> Parties(OfferHex hex, OfferSide own)
    {
        ImmutableArray<OfferSide> others = hex.Others.IsDefault ? [] : hex.Others;
        if (hex.Yours is not null && others.Length >= 2)
        {
            return [.. others.Select((side, index) => new WorldMapSide(index == 0 ? "Three sides: you, " : ", ", side.Name, side.Owner))];
        }

        ImmutableArray<OfferSide> sides = hex.Yours is null ? others : [own, .. others];
        return [.. sides.Select((side, index) => new WorldMapSide(index == 0 ? string.Empty : " vs ", side.Name, side.Owner))];
    }
}
