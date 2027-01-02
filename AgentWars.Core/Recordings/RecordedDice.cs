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

    /// <summary>Reads the kind of a die.</summary>
    /// <remarks>
    /// <para>Purpose: The names are the Electron game's.</para>
    /// <para>When to use: For each recorded die.</para>
    /// <para>Expected outcome: The kind.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> for any other name.</para>
    /// </remarks>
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

    /// <summary>Reads the unit type of a die, which may be no unit type of the port.</summary>
    /// <remarks>
    /// <para>Purpose: The type only names the die in the picture, so an unknown one does not refuse the battle.</para>
    /// <para>When to use: For each recorded die with a unit type.</para>
    /// <para>Expected outcome: The unit type, or null for any other text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
