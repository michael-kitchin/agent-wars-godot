using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Playback;

/// <summary>Groups recorded dice into chips and times them.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>combatDiceChips.ts</c>. Every rule of a chip lives here, so the layer that draws it holds none.</para>
/// <para>When to use: By <see cref="PlaybackScript"/>.</para>
/// <para>Expected outcome: Plain values. Rows follow seat order with the viewer's seat first and Neutral last.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DiceChips
{
    /// <summary>The most lines a chip draws, counting the line for the rows that were cut.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a chip small enough not to bury its neighbors.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxLines = 4;

    /// <summary>The most dice a row shows as single faces.</summary>
    /// <remarks>
    /// <para>Purpose: A larger row shows a tally instead.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxFaces = 3;

    /// <summary>How long a chip takes to fade in, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: A chip does not pop in.</para>
    /// <para>When to use: By <see cref="Opacity"/>.</para>
    /// <para>Expected outcome: Three twentieths of a stage.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double FadeInMs = PlaybackPhase.StageMs * 3 / 20;

    /// <summary>How long a chip takes to fade out, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: A chip does not pop out.</para>
    /// <para>When to use: By <see cref="Opacity"/>.</para>
    /// <para>Expected outcome: A quarter of a stage.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double FadeOutMs = PlaybackPhase.StageMs / 4;

    /// <summary>How many times its beat a chip stays.</summary>
    /// <remarks>
    /// <para>Purpose: The reference keeps a chip for twice the time from the combat mark through the casualties.</para>
    /// <para>When to use: By <see cref="WindowOf"/>.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double WindowScale = 2;

    /// <summary>Tells whether a die hit.</summary>
    /// <remarks>
    /// <para>Purpose: A face at or below the hit number is a hit.</para>
    /// <para>When to use: When tallying a row or coloring a face.</para>
    /// <para>Expected outcome: True for a hit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="roll">The die.</param>
    public static bool IsHit(DieRoll roll)
    {
        ArgumentNullException.ThrowIfNull(roll);
        return roll.Face <= roll.Threshold;
    }

    /// <summary>Gives the tag of a kind of roll.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>TAG_BY_KIND</c>.</para>
    /// <para>When to use: When building a row.</para>
    /// <para>Expected outcome: ATK, DEF, RET or AA.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    public static DiceTag TagOf(DieRollKind kind) => kind switch
    {
        DieRollKind.MeleeDefense => DiceTag.Def,
        DieRollKind.ReturnFire => DiceTag.Ret,
        DieRollKind.AntiAir or DieRollKind.CounterFire => DiceTag.Aa,
        _ => DiceTag.Atk,
    };

    /// <summary>Groups dice into chips.</summary>
    /// <remarks>
    /// <para>Purpose: One chip for each hex, with one row for each kind, roller, unit type, defense and hit number.</para>
    /// <para>When to use: Once for each of the three combat phases of a playback.</para>
    /// <para>Expected outcome: Chips in the order their hexes first appear. Rows sort by kind, then roller (the viewer first, Neutral last), then type (infantry, armor, naval, air), then the higher hit number first.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the dice are null.</para>
    /// </remarks>
    /// <param name="rolls">The dice of one phase.</param>
    /// <param name="viewer">The viewer, or null for every side.</param>
    public static ImmutableArray<DiceChip> Build(IEnumerable<DieRoll> rolls, SeatId? viewer)
    {
        ArgumentNullException.ThrowIfNull(rolls);
        List<DiceChip> chips = [];
        foreach (IGrouping<HexCell, DieRoll> hex in rolls.GroupBy(roll => roll.Cell))
        {
            DiceChipRow[] rows =
            [
                .. hex.GroupBy(roll => (roll.Kind, roll.Owner, roll.Unit, roll.Defense, roll.Threshold))
                    .Select(group => RowOf([.. group]))
                    .OrderBy(row => KindRank(row.Kind))
                    .ThenBy(row => OwnerRank(row.Owner, viewer))
                    .ThenBy(row => row.Unit is { } unit ? UnitRank(unit) : 4)
                    .ThenByDescending(row => row.Threshold),
            ];
            chips.Add(rows.Length <= MaxLines
                ? new DiceChip(hex.Key, [.. rows], 0)
                : new DiceChip(hex.Key, [.. rows.Take(MaxLines - 1)], rows.Length - (MaxLines - 1)));
        }

        return [.. chips];
    }

    /// <summary>Gives how long chips of one phase stay.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>combatDiceWindowForPhase</c>.</para>
    /// <para>When to use: By <see cref="PlaybackScript"/>.</para>
    /// <para>Expected outcome: From the combat start to twice the beat's length later, or an empty window when the beat has no length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="startMs">When combat shows.</param>
    /// <param name="beatEndMs">When the beat of this phase ends.</param>
    public static (double Start, double End) WindowOf(double startMs, double beatEndMs) =>
        beatEndMs > startMs ? (startMs, startMs + ((beatEndMs - startMs) * WindowScale)) : (startMs, beatEndMs);

    /// <summary>Gives a chip's opacity at a time.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>combatDiceChipOpacity</c>: a fade in, a hold and a fade out.</para>
    /// <para>When to use: For every chip, every frame.</para>
    /// <para>Expected outcome: 0 outside the window, otherwise a value up to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The time since the playback started.</param>
    /// <param name="start">The window's start.</param>
    /// <param name="end">The window's end.</param>
    public static double Opacity(double elapsed, double start, double end)
    {
        if (!(end > start) || elapsed < start || elapsed >= end)
        {
            return 0;
        }

        return Math.Min(1, Math.Min((elapsed - start) / FadeInMs, (end - elapsed) / FadeOutMs));
    }

    /// <summary>Builds the row of one group of dice.</summary>
    /// <remarks>
    /// <para>Purpose: Tallies hits and keeps the faces of a small group.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="group">The dice with one key.</param>
    private static DiceChipRow RowOf(DieRoll[] group)
    {
        DieRoll first = group[0];
        ImmutableArray<double> faces = group.Length <= MaxFaces ? [.. group.Select(roll => roll.Face).Order()] : [];
        return new DiceChipRow { Tag = TagOf(first.Kind), Kind = first.Kind, Owner = first.Owner, Unit = first.Unit, Defense = first.Defense, Threshold = first.Threshold, RollCount = group.Length, HitCount = group.Count(IsHit), Faces = faces };
    }

    /// <summary>Ranks a kind of roll in a chip.</summary>
    /// <remarks>
    /// <para>Purpose: Attacks first, then return fire, melee defense and anti-air.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: 0 to 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    private static int KindRank(DieRollKind kind) => kind switch
    {
        DieRollKind.AirStrike => 0,
        DieRollKind.Ranged => 1,
        DieRollKind.Melee => 2,
        DieRollKind.ReturnFire => 3,
        DieRollKind.MeleeDefense => 4,
        DieRollKind.AntiAir => 5,
        _ => 6,
    };

    /// <summary>Ranks a roller in a chip.</summary>
    /// <remarks>
    /// <para>Purpose: The viewer's seat first, other seats in order, and Neutral or nobody last.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A small number, larger for later rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The roller.</param>
    /// <param name="viewer">The viewer, or null.</param>
    private static int OwnerRank(Owner? owner, SeatId? viewer) =>
        owner?.Seat is not { } seat ? int.MaxValue : seat == viewer ? 0 : seat.Number;

    /// <summary>Ranks a unit type in a chip.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry, armor, naval, air, then anything else.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: 0 to 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type.</param>
    private static int UnitRank(UnitType type) => type switch
    {
        UnitType.Infantry => 0,
        UnitType.Armor => 1,
        UnitType.Naval => 2,
        UnitType.Air => 3,
        _ => 4,
    };
}
