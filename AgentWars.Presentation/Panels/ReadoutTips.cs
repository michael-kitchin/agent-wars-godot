using System.Globalization;
using AgentWars.Core.Production;
using AgentWars.Core.Text;

namespace AgentWars.Presentation.Panels;

/// <summary>The sentences of the top bar's readout tips.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's tips for Production, Credits, Forces, the home readouts and Cities, which sit on the readouts although they are not controls.</para>
/// <para>When to use: When the readouts are made.</para>
/// <para>Expected outcome: Plain sentences.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReadoutTips
{
    /// <summary>The tip of Production for one side.</summary>
    public const string Production = "The production your cities can add each turn. A city adds its share only while it is building, and a city on the neutral border adds none.";

    /// <summary>The tip of Production while View as is All sides.</summary>
    public const string AllSidesProduction = "The production every side's cities can add each turn, added together. A city adds its share only while it is building, and a city on the neutral border adds none.";

    /// <summary>The tip of Your home.</summary>
    public const string YourHome = "Hexes of your home region that you hold, out of all its hexes.";

    /// <summary>The tip of Enemy homes.</summary>
    public const string EnemyHomes = "Hexes of every active enemy home that you hold, out of all of those hexes.";

    /// <summary>Makes the tip of Forces.</summary>
    /// <remarks>
    /// <para>Purpose: Lists each unit type that counts toward the cap against its cap. Mercenaries are not in the list.</para>
    /// <para>When to use: When the Forces readout is made.</para>
    /// <para>Expected outcome: "Units you have fielded, out of the most this game size allows: infantry 3 of 12, ...".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="breakdown">The types with their counts.</param>
    /// <param name="allSides">Whether the viewer sees every side.</param>
    public static string Forces(string breakdown, bool allSides) =>
        $"{(allSides ? "Units every side still playing has fielded, out of the most this game size allows them" : "Units you have fielded, out of the most this game size allows")}: {breakdown}.";

    /// <summary>Makes the tip of Credits.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatCreditsTooltip</c>: the balance, the upkeep, the hire amount already taken, and what a credits item is worth.</para>
    /// <para>When to use: When the Credits readout is made.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="credits">The balance.</param>
    /// <param name="upkeep">The upkeep for each turn.</param>
    /// <param name="pendingHires">What this turn's hire orders took from the balance.</param>
    /// <param name="mercenaries">How many mercenaries the seat has.</param>
    public static string Credits(int credits, int upkeep, int pendingHires, int mercenaries) =>
        string.Create(CultureInfo.InvariantCulture, $"Credits pay for mercenaries. You hold {Amount(credits)}. Upkeep for your {mercenaries} {Counted.Word(mercenaries, "mercenary", "mercenaries")} is {Amount(upkeep)} per turn. This turn's hire orders already took {Amount(pendingHires)} from that balance, and removing an order returns it. Credits from this turn's production arrive before upkeep is paid. If credits run short, random mercenaries desert. A Credits build item turns one infantry's price in production into {BuildRules.CreditsPerItem} credits.");

    /// <summary>Writes an amount of credits.</summary>
    /// <remarks>
    /// <para>Purpose: The reference puts the credits sign before the number and groups thousands.</para>
    /// <para>When to use: In the credits tip and the readout.</para>
    /// <para>Expected outcome: For example ¤1,200.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The amount.</param>
    public static string Amount(int value) => "¤" + value.ToString(CultureInfo.InvariantCulture);
}
