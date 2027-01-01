using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Battles;

/// <summary>The piles of a battle's sub-units, keyed by stand-in unit IDs.</summary>
/// <remarks>
/// <para>Purpose: Lets the coin layers and the playback script draw a battle without a second copy. A stand-in ID comes from <see cref="TacticalLossIds"/> and never reaches a text.</para>
/// <para>When to use: Built from each <see cref="BattleView"/> that the screen shows.</para>
/// <para>Expected outcome: Piles ordered as on the world map. Nothing is last seen, because a battle has no fog on its ground.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleUnitBoard : IUnitBoard
{
    private readonly FrozenDictionary<HexCell, UnitPile> _pileByCell;

    private readonly FrozenSet<SeatId> _aiSeats;

    private BattleUnitBoard(SeatId? viewer, bool observing, ImmutableArray<UnitPile> piles, IReadOnlySet<SeatId> aiSeats)
    {
        Viewer = viewer;
        IsObserving = observing || viewer is null;
        Piles = piles;
        _pileByCell = piles.ToFrozenDictionary(pile => pile.Cell);
        _aiSeats = aiSeats.ToFrozenSet();
    }

    /// <inheritdoc />
    public SeatId? Viewer { get; }

    /// <inheritdoc />
    public bool IsObserving { get; }

    /// <inheritdoc />
    public ImmutableArray<UnitPile> Piles { get; }

    /// <inheritdoc />
    public ImmutableArray<LastSeenGroup> LastSeen => [];

    /// <inheritdoc />
    public UnitPile? PileAt(HexCell cell) => _pileByCell.GetValueOrDefault(cell);

    /// <inheritdoc />
    public bool IsMirrored(Owner owner) => owner.Seat is not { } seat || _aiSeats.Contains(seat);

    /// <summary>Builds the board of a battle view.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each sub-unit a stand-in ID and groups them in piles.</para>
    /// <para>When to use: For every view of a battle that goes on screen, and for the view before a beat.</para>
    /// <para>Expected outcome: One pile for each cell that holds a sub-unit.</para>
    /// <para>Exceptions: <see cref="FormatException"/> when a sub-unit's ID cannot be read.</para>
    /// </remarks>
    /// <param name="view">The battle view.</param>
    /// <param name="viewer">The seat the view is for, or null for every side.</param>
    /// <param name="aiSeats">The seats whose coins face mirrored.</param>
    /// <param name="observing">Whether the viewer only watches. A null viewer always does.</param>
    /// <param name="origins">The flag code of each world unit, which its sub-units show, or null when none is known.</param>
    /// <param name="settings">The options of the match, which say whether a damaged sub-unit cracks. Null cracks nothing.</param>
    public static BattleUnitBoard Create(BattleView view, SeatId? viewer, IReadOnlySet<SeatId> aiSeats, bool observing = false, IReadOnlyDictionary<UnitId, string?>? origins = null, MatchSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(aiSeats);
        List<BoardUnit> units = [];
        for (int index = 0; index < view.Units.Length; index++)
        {
            BattleUnitView row = view.Units[index];
            UnitId standIn = StandIn(row.Id);
            units.Add(new BoardUnit(standIn, row.Owner, row.Cell, index)
            {
                Label = Planning.BattleNames.Of(standIn),
                // A sub-unit flies the flag of the world unit it was split from, as that unit does on the world map.
                OriginCode = SubUnitId.TryParse(row.Id) is { } sub ? origins?.GetValueOrDefault(sub.Parent) : null,
                IsMercenary = row.IsMercenary,
                Carrier = row.EmbarkedOn is null ? null : StandIn(row.EmbarkedOn),
                StepsLost = row.StepsLost,
                Crack = settings is null ? CrackLevel.None : CrackLevels.Of(settings, row.Type, row.StepsLost),
            });
        }

        ImmutableArray<UnitPile> piles =
        [
            .. units.GroupBy(unit => unit.Cell)
                .Select(group => MapBoard.PileOf(group.Key, group, viewer))
                .OrderBy(pile => pile.Cell),
        ];
        return new BattleUnitBoard(viewer, observing, piles, aiSeats);
    }

    /// <summary>Gives the stand-in ID of a sub-unit's text.</summary>
    /// <param name="text">The sub-unit's ID as the battle view writes it.</param>
    internal static UnitId StandIn(string text) =>
        TacticalLossIds.ParseText(text) ?? throw new FormatException("A sub-unit's ID cannot be read.");
}
