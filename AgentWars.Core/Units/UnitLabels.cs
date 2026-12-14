using System.Globalization;
using System.Text;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Units;

/// <summary>Writes the name that texts for a seat use for a unit.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's name from a unit ID: the number from the ID, then the noun for the unit's type. A unit of an AI side counts in Roman numerals and a unit of a human side in ordinals such as <c>2nd</c>. The side letter in the ID tells which, so no seat list is needed.</para>
/// <para>When to use: In refusals and reports that name a unit.</para>
/// <para>Expected outcome: Text such as <c>3rd Infantry</c> or <c>IV Fleet</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitLabels
{
    /// <summary>The Roman numeral symbols, largest first.</summary>
    /// <remarks>
    /// <para>Purpose: Drives the numeral conversion.</para>
    /// <para>When to use: By <see cref="Roman"/>.</para>
    /// <para>Expected outcome: Thirteen pairs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly (int Value, string Symbol)[] Numerals =
    [
        (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"), (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I"),
    ];

    /// <summary>Names a unit.</summary>
    /// <remarks>
    /// <para>Purpose: The number and noun of the unit.</para>
    /// <para>When to use: Wherever a text names a unit.</para>
    /// <para>Expected outcome: The label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public static string Of(UnitId unit) => Of(unit, unit.Ordinal);

    /// <summary>Gives the label of a unit with a number that is not its ID's.</summary>
    /// <remarks>
    /// <para>Purpose: The reference numbers a unit by its persisted display order, which can differ from the number in its ID.</para>
    /// <para>When to use: When the display order of the unit is known.</para>
    /// <para>Expected outcome: The number, as a Roman numeral for an AI side and an ordinal for a human one, then the noun of the type. A number below 1 reads as 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="number">The number to show.</param>
    public static string Of(UnitId unit, int number)
    {
        GameLog.Trace("Labelling unit {0}", unit);
        int shown = Math.Max(1, number);
        string text = unit.Side.Kind == SeatKind.Ai ? Roman(shown) : Ordinal(shown);
        return string.Create(CultureInfo.InvariantCulture, $"{text} {Noun(unit.Type)}");
    }

    /// <summary>Gives the noun for a type.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's nouns.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Infantry, Armored, Fleet, Squadron or Missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    private static string Noun(UnitType type) => type switch
    {
        UnitType.Infantry => "Infantry",
        UnitType.Armor => "Armored",
        UnitType.Naval => "Fleet",
        UnitType.Air => "Squadron",
        _ => "Missile",
    };

    /// <summary>Writes a number as an ordinal.</summary>
    /// <remarks>
    /// <para>Purpose: 1st, 2nd, 3rd, 4th, with 11th to 13th and 111th to 113th as exceptions.</para>
    /// <para>When to use: By <see cref="Of"/> for human sides.</para>
    /// <para>Expected outcome: The digits and the suffix, with no thousands separator.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The number, at least 1.</param>
    private static string Ordinal(int value)
    {
        int teens = value % 100;
        string suffix = teens is >= 11 and <= 13 ? "th" : (value % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
        return string.Create(CultureInfo.InvariantCulture, $"{value:N0}{suffix}");
    }

    /// <summary>Writes a number as a Roman numeral.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's loop over the symbols.</para>
    /// <para>When to use: By <see cref="Of"/> for AI sides.</para>
    /// <para>Expected outcome: The numeral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The number, at least 1.</param>
    private static string Roman(int value)
    {
        var text = new StringBuilder();
        int remaining = Math.Max(1, value);
        foreach ((int size, string symbol) in Numerals)
        {
            while (remaining >= size)
            {
                text.Append(symbol);
                remaining -= size;
            }
        }

        return text.ToString();
    }
}
