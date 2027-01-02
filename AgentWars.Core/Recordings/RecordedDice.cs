using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Recordings;

/// <summary>Reads the dice that a recorded turn or beat rolled.</summary>
/// <remarks>
/// <para>Purpose: A turn's dice and a beat's dice are stored alike, and differ only in the map that their cells must lie on.</para>
/// <para>When to use: While a recorded result is converted.</para>
/// <para>Expected outcome: One die for each row.</para>
/// <para>Exceptions: <see cref="RecordingException"/> when a row is damaged.</para>
/// </remarks>
internal static class RecordedDice
{
    /// <summary>Converts the dice rows.</summary>
    /// <remarks>
    /// <para>Purpose: Checks each row.</para>
    /// <para>When to use: Once for each dice list.</para>
    /// <para>Expected outcome: The dice in the file's order.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> when a row is damaged or its cell is refused.</para>
    /// </remarks>
    /// <param name="rows">The rows, or null.</param>
    /// <param name="names">The recording's seats.</param>
    /// <param name="cell">Reads and checks a die's cell.</param>
    /// <returns>The dice.</returns>
    public static ImmutableArray<DieRoll> Read(List<DieJson>? rows, RecordingNames names, Func<string?, HexCell> cell) =>
        [.. RecordingNames.Guard(rows).Select(row => new DieRoll
        {
            Kind = DieKind(row.Kind),
            Owner = row.Player is null ? null : names.Owner(row.Player),
            Unit = row.UnitType is null ? null : UnitTypeOrNull(row.UnitType),
            Defense = row.InfrastructureType switch
            {
                "urban" => StrikeTarget.Urban,
                "airport" => StrikeTarget.Airport,
                "seaport" => StrikeTarget.Seaport,
                _ => null,
            },
            Threshold = row.Threshold ?? throw RecordingNames.Damaged(),
            Face = row.Face ?? throw RecordingNames.Damaged(),
            Cell = cell(row.AnchorH3Index),
        })];

    private static DieRollKind DieKind(string? text) => text switch
    {
        "airStrike" => DieRollKind.AirStrike,
        "antiAir" => DieRollKind.AntiAir,
        "infrastructureCounterFire" => DieRollKind.CounterFire,
        "ranged" => DieRollKind.Ranged,
        "returnFire" => DieRollKind.ReturnFire,
        "meleeAttack" => DieRollKind.Melee,
        "meleeDefense" => DieRollKind.MeleeDefense,
        _ => throw RecordingNames.Damaged(),
    };

    private static UnitType? UnitTypeOrNull(string text)
    {
        try
        {
            return StoredText.ParseUnitType(text);
        }
        catch (MatchStorageException)
        {
            return null;
        }
    }
}
