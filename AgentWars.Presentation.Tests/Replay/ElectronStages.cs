using System.Text.Json;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>The start of every stage of one recorded result, worked out the way the Electron game does.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildResolutionPlaybackState</c> and <c>getResolutionPlaybackPhase</c> over the lists that the committed extract keeps, so the port's own timeline can be compared with it on every turn of both matches.</para>
/// <para>When to use: By <see cref="ReplayFramesTests"/>.</para>
/// <para>Expected outcome: Eleven start times and the total, in milliseconds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Starts">The start of each stage in the order sight lines, outbound, air combat, air casualties, return, ranged combat, ranged casualties, movement, melee combat, melee casualties, and then the total.</param>
public sealed record ElectronStages(double[] Starts)
{
    /// <summary>The names of the stages, in the order of <see cref="Starts"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a failure message readable.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Eleven names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string[] Names { get; } = ["sight", "outbound", "air combat", "air casualties", "return", "ranged", "ranged casualties", "movement", "melee", "melee casualties", "total"];

    /// <summary>Works out the stages of a result.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the reference's flags to the extract's lists, except the two ranged stages, which follow the corrected rule: the ranged combat stage has time only with <c>rangedCombatHexes</c>, and the ranged casualty stage only with <c>rangedCasualtyHexes</c>. The reference also played each of them for the hexes of another fight (<c>rangedCombatHexes ?? combatHexes</c> and its casualty twin), which <see cref="ExtraStages"/> reports. A missile launch counts as an outbound move and as an air combat hex, and a missile victim as an air casualty hex.</para>
    /// <para>When to use: For each recorded result.</para>
    /// <para>Expected outcome: The stages.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The result, as the extract keeps it.</param>
    public static ElectronStages Of(JsonElement result)
    {
        bool airReturn = Items(result, "airStrikeMoves").Concat(Items(result, "airDropMoves")).Any(move => move.TryGetProperty("returnsToBase", out JsonElement flag) && flag.ValueKind == JsonValueKind.True);
        bool[] flags =
        [
            Has(result, "sightCues"),
            Has(result, "airStrikeMoves") || Has(result, "airDropMoves") || Has(result, "missileLaunches"),
            Has(result, "airStrikeHexes") || Has(result, "missileLaunches"),
            Has(result, "airStrikeCasualtyHexes") || Has(result, "missileStrikeRemovedUnits"),
            airReturn,
            Has(result, "rangedCombatHexes"),
            Has(result, "rangedCasualtyHexes"),
            Has(result, "humanMoves") || Has(result, "aiMoves"),
            Has(result, "meleeCombatHexes") || Has(result, "controlLossLightningHexes"),
            Has(result, "meleeCasualtyHexes"),
        ];
        double[] starts = new double[11];
        double clock = 0;
        for (int stage = 0; stage < flags.Length; stage++)
        {
            starts[stage] = clock;
            clock += flags[stage] ? 1500 : 0;
        }

        starts[^1] = clock;
        return new ElectronStages(starts);
    }

    /// <summary>Tells which ranged stage the reference would have played empty for another fight.</summary>
    /// <remarks>
    /// <para>Purpose: The reference falls back to the hexes of any fight when the ranged list is empty, so it adds a stage that the corrected rule leaves out. The test lists the turns where that happens.</para>
    /// <para>When to use: By <see cref="ReplayFramesTests"/>, for each recorded result.</para>
    /// <para>Expected outcome: Whether the combat stage and whether the casualty stage would be added.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The result, as the extract keeps it.</param>
    public static (bool Combat, bool Casualty) ExtraStages(JsonElement result) =>
        (!Has(result, "rangedCombatHexes") && Has(result, "combatHexes"), !Has(result, "rangedCasualtyHexes") && Has(result, "casualtyHexes"));

    /// <summary>Tells whether a list in the result has entries.</summary>
    /// <remarks>
    /// <para>Purpose: The reference tests <c>length &gt; 0</c> on each list.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: True for a list with at least one entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The result.</param>
    /// <param name="name">The list's name.</param>
    private static bool Has(JsonElement result, string name) => Items(result, name).Length > 0;

    /// <summary>Lists the entries of a list in the result.</summary>
    /// <remarks>
    /// <para>Purpose: A missing or null list is empty.</para>
    /// <para>When to use: By <see cref="Has"/>.</para>
    /// <para>Expected outcome: The entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The result.</param>
    /// <param name="name">The list's name.</param>
    private static JsonElement[] Items(JsonElement result, string name) =>
        result.TryGetProperty(name, out JsonElement list) && list.ValueKind == JsonValueKind.Array ? [.. list.EnumerateArray()] : [];
}
