using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Core.Views;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>Builds the tooltip of a hex inside a battle.</summary>
/// <remarks>
/// <para>Purpose: Names the hex with its battle code, then Features, Terrain, Weather and Effects. A hex that holds exactly one unit adds that unit's Unit, DOB and Mercenary lines and its Bonuses. A battle's hex has no Control, Production or Tech line.</para>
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
        List<ImmutableArray<TipRun>> lines =
        [
            [new TipRun($"({planning.Context.Area.TryCode(cell) ?? "?"})", TipRunStyle.Bold)],
        ];
        List<string> features = [];
        if (row is not null)
        {
            AddFeature(features, row.Urban, "Urban");
            AddFeature(features, row.Seaport, "Seaport");
            AddFeature(features, row.Airport, "Airport");
            AddFeature(features, row.Fortified is not null, "Fortified");
            AddFeature(features, row.Rubble, "Rubble");
        }

        if (features.Count > 0)
        {
            lines.Add(HexTooltipLine.Labeled("Features", string.Join(", ", features)));
        }

        lines.Add(HexTooltipLine.Labeled("Terrain", [new TipRun(TerrainWord(kind), Icon: HexTooltipTerrain.Swatch(kind))]));
        if (planning.Battle.WeatherLevel != BonusLevel.Off && planning.Battle.Weather is { } weather)
        {
            lines.Add(HexTooltipLine.Labeled("Weather", [new TipRun(weather.ToString(), Icon: HexTooltipTerrain.WeatherIcon(weather))]));
        }

        if (EffectsOf(planning, cell) is { } effects)
        {
            lines.Add(effects);
        }

        TipText hex = HexTooltipLine.Stack(lines);
        SubUnit[] here = [.. planning.Battle.SubUnits.Where(unit => unit.Cell == cell && unit.EmbarkedOn is null)];
        if (here.Length == 1 && identityOf?.Invoke(here[0]) is { } token
            && BonusesTip.Describe(token.Birth, planning.Context.State.Settings.Bonuses, token.Identity) is { } bonuses)
        {
            return new TipText([.. hex.Lines, [new TipRun(string.Empty, TipRunStyle.SectionGap)], .. bonuses.Lines]);
        }

        return hex;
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
    /// <para>Purpose: The cover that the hex gives to a surface and an air target.</para>
    /// <para>When to use: By <see cref="Build"/> and by the order tips.</para>
    /// <para>Expected outcome: The line, or null when the hex gives no cover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="planning">The battle.</param>
    /// <param name="cell">The hex.</param>
    private static ImmutableArray<TipRun>? EffectsOf(BattlePlanning planning, HexCell cell)
    {
        TerrainCoverPair pair = TerrainCoverRules.PairFor(BattleCover.PlaceOf(planning.Context.Terrain, cell));
        List<IEnumerable<TipRun>> clauses = [];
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
