using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>Builds the tooltip of a hex inside a battle.</summary>
/// <remarks>
/// <para>Purpose: Names the cell with the code of the battle's hex and its own, as in <c>(E8.AB)</c>, then Features (Airport, Seaport, Road, Rail), Terrain (with Urban, Rubble or Fortified urban after the kind), Weather and Effects. A hex that holds exactly one unit adds that unit's Unit, DOB and Mercenary lines and its Bonuses. A battle's hex has no Control, Production or Tech line.</para>
/// <para>When to use: When the pointer rests on a hex of the battle and no order tip replaces it.</para>
/// <para>Expected outcome: The tip, or null when the hex is outside the battle.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null planning.</para>
/// </remarks>
public static class BattleHexTooltip
{
    /// <summary>Builds the tip of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the order and wording of the lines.</para>
    /// <para>When to use: Each time the hovered hex or the battle changes.</para>
    /// <para>Expected outcome: A tip with a heading line and the lines that apply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="planning">The battle as the rules see it.</param>
    /// <param name="cell">The hovered hex.</param>
    /// <param name="identityOf">Gives the Unit, DOB and Mercenary lines and the birth facts of a unit's tip, or null when the unit has none.</param>
    public static TipText? Build(BattlePlanning planning, HexCell cell, Func<SubUnit, (UnitIdentity? Identity, BirthFacts? Birth)>? identityOf = null)
    {
        ArgumentNullException.ThrowIfNull(planning);
        if (!planning.Context.Area.Contains(cell))
        {
            return null;
        }

        BattleCellView? row = planning.View.Cells.FirstOrDefault(candidate => candidate.Cell == cell);
        TerrainKind kind = planning.Context.Terrain.KindAt(cell);
        List<ImmutableArray<TipRun>> lines = [Heading(planning, cell)];
        List<string> features = [];
        if (row is not null)
        {
            AddFeature(features, row.Airport, "Airport");
            AddFeature(features, row.Seaport, "Seaport");
            AddFeature(features, HasLine(row.Road), "Road");
            AddFeature(features, HasLine(row.Rail), "Rail");
        }

        if (features.Count > 0)
        {
            lines.Add(HexTooltipLine.Labeled("Features", string.Join(", ", features)));
        }

        lines.Add(HexTooltipLine.Labeled("Terrain", HexTooltipLine.Joined(TerrainGroups(kind, row))));
        if (planning.Battle.WeatherLevel != BonusLevel.Off && planning.Battle.Weather is { } weather)
        {
            lines.Add(HexTooltipLine.Labeled("Weather", [new TipRun(weather.ToString(), Icon: HexTooltipTerrain.WeatherIcon(weather))]));
        }

        if (EffectsOf(planning, cell, row) is { } effects)
        {
            lines.Add(effects);
        }

        TipText hex = HexTooltipLine.Stack(lines);
        return UnitTip(planning, cell, identityOf) is { } bonuses ? Followed(hex, bonuses) : hex;
    }

    /// <summary>Joins two tips into one, with a gap between them.</summary>
    /// <remarks>
    /// <para>Purpose: A hex's facts or an order's hint, followed by the tip of the one unit under the pointer, so that neither is dropped.</para>
    /// <para>When to use: Where one panel has to hold both.</para>
    /// <para>Expected outcome: The first tip's lines, a section gap, then the second's.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null tip.</para>
    /// </remarks>
    /// <param name="first">The tip on top.</param>
    /// <param name="second">The tip under it.</param>
    public static TipText Followed(TipText first, TipText second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        return new TipText([.. first.Lines, [new TipRun(string.Empty, TipRunStyle.SectionGap)], .. second.Lines]);
    }

    /// <summary>Gives the tip of the one unit on a cell: its Unit, DOB and Mercenary lines and its Bonuses.</summary>
    /// <remarks>
    /// <para>Purpose: The pointer on a lone unit's coin shows that unit's own tip, as on the world map, and the hex tip ends with the same lines.</para>
    /// <para>When to use: For a cell that may hold one unit that is not embarked.</para>
    /// <para>Expected outcome: The unit's tip, or null when the cell holds no unit or more than one, or the unit has no known identity.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the planning is null.</para>
    /// </remarks>
    /// <param name="planning">The battle's planning state.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="identityOf">Gives the identity and birth facts of a unit's tip, or null when the unit has none.</param>
    public static TipText? UnitTip(BattlePlanning planning, HexCell cell, Func<SubUnit, (UnitIdentity? Identity, BirthFacts? Birth)>? identityOf)
    {
        ArgumentNullException.ThrowIfNull(planning);
        return LoneUnit(planning, cell) is { } unit ? Describe(planning, unit, identityOf) : null;
    }

    /// <summary>Gives the tip of one sub-unit, wherever it stands and whatever stands with it.</summary>
    /// <remarks>
    /// <para>Purpose: The rows of a battle's stack callout and selection panel name units that share a cell, so <see cref="UnitTip"/>, which reads a cell, can't describe them.</para>
    /// <para>When to use: For a row of a battle's board, whose unit ID is the stand-in of a sub-unit.</para>
    /// <para>Expected outcome: The same tip as the sub-unit's piece has when it stands alone, or null for an ID that names no sub-unit of the battle and for a unit with no known identity.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the planning is null.</para>
    /// </remarks>
    /// <param name="planning">The battle's planning state.</param>
    /// <param name="standIn">The stand-in of the sub-unit (<see cref="TacticalLossIds.Encode"/>).</param>
    /// <param name="identityOf">Gives the identity and birth facts of a unit's tip, or null when the unit has none.</param>
    public static TipText? SubUnitTip(BattlePlanning planning, UnitId standIn, Func<SubUnit, (UnitIdentity? Identity, BirthFacts? Birth)>? identityOf)
    {
        ArgumentNullException.ThrowIfNull(planning);
        return TacticalLossIds.Decode(standIn) is { } id && planning.Battle.SubUnits.FirstOrDefault(unit => unit.Id == id) is { } found
            ? Describe(planning, found, identityOf)
            : null;
    }

    /// <summary>Writes the tip of a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: A piece and a row that name the same sub-unit read the same.</para>
    /// <para>When to use: By <see cref="UnitTip"/> and <see cref="SubUnitTip"/>.</para>
    /// <para>Expected outcome: The parent's tip with lines for the sub-unit's name, as the battle's rows and reports write it, and its own strength, or null for a unit with no known identity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="planning">The battle's planning state.</param>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="identityOf">Gives the identity and birth facts of a unit's tip, or null when the unit has none.</param>
    private static TipText? Describe(BattlePlanning planning, SubUnit unit, Func<SubUnit, (UnitIdentity? Identity, BirthFacts? Birth)>? identityOf)
    {
        if (identityOf?.Invoke(unit) is not { } token)
        {
            return null;
        }

        MatchSettings settings = planning.Context.State.Settings;
        return BonusesTip.Describe(token.Birth, settings.Bonuses, token.Identity is { } identity ? identity with { SubUnit = BattleLabels.Of(unit.Id), Strength = StrengthOf(settings, unit) } : null);
    }

    /// <summary>The hits a sub-unit has left, for its tip.</summary>
    /// <remarks>
    /// <para>Purpose: A sub-unit's own strength, not its parent's from before the battle. Nothing is repaired in a battle, so there is no price.</para>
    /// <para>When to use: By <see cref="Describe"/>.</para>
    /// <para>Expected outcome: Null with step losses off and for a missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="unit">The sub-unit.</param>
    private static StrengthLine? StrengthOf(MatchSettings settings, SubUnit unit) =>
        unit.Type != UnitType.Missile && StrengthText.Of(settings, unit.Type, unit.StepsLost) is { } numbers
            ? new StrengthLine(numbers, DamageMarks.Of(settings, unit.Type, unit.StepsLost), null)
            : null;

    /// <summary>Tells whether a cell has a unit tip, without writing it.</summary>
    /// <remarks>
    /// <para>Purpose: The tooltip layer asks each frame whether the pointer is on a lone unit with a tip, and writes the tip only when its target changes.</para>
    /// <para>When to use: In place of testing <see cref="UnitTip"/> for null.</para>
    /// <para>Expected outcome: True exactly when <see cref="UnitTip"/> gives a tip.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the planning is null.</para>
    /// </remarks>
    /// <param name="planning">The battle's planning state.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="identityOf">Gives the identity and birth facts of a unit's tip, or null when the unit has none.</param>
    public static bool HasUnitTip(BattlePlanning planning, HexCell cell, Func<SubUnit, (UnitIdentity? Identity, BirthFacts? Birth)>? identityOf)
    {
        ArgumentNullException.ThrowIfNull(planning);
        return LoneUnit(planning, cell) is { } unit && identityOf?.Invoke(unit) is not null;
    }

    /// <summary>Gives the one unit on a cell that is not embarked.</summary>
    /// <param name="planning">The battle's planning state.</param>
    /// <param name="cell">The cell.</param>
    /// <returns>The unit, or null when the cell holds none or more than one.</returns>
    private static SubUnit? LoneUnit(BattlePlanning planning, HexCell cell)
    {
        SubUnit? lone = null;
        foreach (SubUnit unit in planning.Battle.SubUnits)
        {
            if (unit.Cell == cell && unit.EmbarkedOn is null)
            {
                if (lone is not null)
                {
                    return null;
                }

                lone = unit;
            }
        }

        return lone;
    }

    /// <summary>Gives the first line: the cell's code, then its place name with the countries' flags.</summary>
    /// <remarks>
    /// <para>Purpose: The reference puts the tactical naming caption after the cell's code. The caption is worked out for this cell only.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The bold code, and the caption's runs after a space when the cell has one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="planning">The battle's planning state.</param>
    /// <param name="cell">The hovered cell.</param>
    private static ImmutableArray<TipRun> Heading(BattlePlanning planning, HexCell cell)
    {
        List<TipRun> heading = [new TipRun($"({MapCodes.For(planning.Context.Map).TryCode(planning.Battle.Hex) ?? "?"}.{planning.Context.Area.TryCode(cell) ?? "?"})", TipRunStyle.Bold)];
        if (planning.Context.Map.TacticalPlaces.Of(cell) is { CaptionText.Length: > 0 } place)
        {
            heading.Add(new TipRun(" "));
            heading.AddRange(place.Caption.Select(part => new TipRun(part.Text, part.IsHeading ? TipRunStyle.Bold : TipRunStyle.Plain, part.FlagCode)));
        }

        return [.. heading];
    }

    /// <summary>Gives the items of the Terrain line: the kind, then one variant of the cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference keeps Urban, Rubble and Fortified on the Terrain line and not on Features. Rubble wins over a fortification, which wins over Urban.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The kind with its chip, and the variant with its swatch when the cell has one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The terrain kind.</param>
    /// <param name="row">The cell's row, or null.</param>
    private static IEnumerable<IEnumerable<TipRun>> TerrainGroups(TerrainKind kind, BattleCellView? row)
    {
        yield return [new TipRun(TerrainWord(kind), Icon: HexTooltipTerrain.Swatch(kind))];
        if (row is null)
        {
            yield break;
        }

        if (row.Rubble)
        {
            yield return [new TipRun("Rubble", Icon: TipIcon.SwatchRubble)];
        }
        else if (row.Fortified is not null)
        {
            yield return [new TipRun("Fortified urban", Icon: TipIcon.SwatchUrban)];
        }
        else if (row.Urban)
        {
            yield return [new TipRun("Urban", Icon: TipIcon.SwatchUrban)];
        }
    }

    /// <summary>Names a terrain kind as the reference does.</summary>
    /// <param name="kind">The kind.</param>
    internal static string TerrainWord(TerrainKind kind)
    {
        string name = TerrainKindNames.Of(kind);
        return string.Concat(char.ToUpperInvariant(name[0]).ToString(), name.AsSpan(1));
    }

    /// <summary>Gives the Effects line of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: What the ground does to movement and range, then the cover that the hex gives to a surface and an air target, as in the reference.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The line, or null when the hex has no effect.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="planning">The battle.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="row">The cell's row, or null.</param>
    private static ImmutableArray<TipRun>? EffectsOf(BattlePlanning planning, HexCell cell, BattleCellView? row)
    {
        var ground = new BattleGround(planning.Context.Terrain.KindAt(cell), row?.Urban == true, row?.Rubble == true, row is not null && (HasLine(row.Road) || HasLine(row.Rail)));
        TerrainCoverPair pair = TerrainCoverRules.PairFor(BattleCover.PlaceOf(planning.Context.Terrain, cell));
        List<IEnumerable<TipRun>> clauses = [.. BattleTerrainEffects.Clauses(ground).Select(clause => new[] { clause })];
        AddCover(clauses, pair.Surface, "Ground & Naval Cover");
        AddCover(clauses, pair.Air, "Air Cover");
        return clauses.Count == 0 ? null : HexTooltipLine.Labeled("Effects", HexTooltipLine.Joined(clauses));
    }

    /// <summary>Adds a cover clause with its arrow.</summary>
    /// <param name="clauses">The clauses.</param>
    /// <param name="value">The cover value.</param>
    /// <param name="label">The clause's label.</param>
    private static void AddCover(List<IEnumerable<TipRun>> clauses, int value, string label)
    {
        if (value > 0)
        {
            clauses.Add([new TipRun(label, Icon: value >= 2 ? TipIcon.DoubleUp : TipIcon.Up)]);
        }
    }

    /// <summary>Tells whether a road or a railway touches a cell.</summary>
    /// <param name="sides">The sides that the line crosses, which can be missing.</param>
    private static bool HasLine(ImmutableArray<bool> sides) => !sides.IsDefaultOrEmpty && sides.Any(side => side);

    /// <summary>Adds a feature name when it applies.</summary>
    /// <param name="features">The names.</param>
    /// <param name="applies">Whether it applies.</param>
    /// <param name="name">The name.</param>
    private static void AddFeature(List<string> features, bool applies, string name)
    {
        if (applies)
        {
            features.Add(name);
        }
    }
}
