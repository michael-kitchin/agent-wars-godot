using AgentWars.Core.Edits;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Build;

/// <summary>The edits of the hire panel.</summary>
/// <remarks>
/// <para>Purpose: Turns a press of the hire button or an order's remove button into an edit, and checks a raise against the credits and capacity first, as the reference's panel does, so that the player sees the shortage without a round trip.</para>
/// <para>When to use: When a control of the hire panel is used.</para>
/// <para>Expected outcome: An edit, or null when nothing can be sent.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HireChange
{
    /// <summary>Reads a count field as the reference does.</summary>
    /// <remarks>
    /// <para>Purpose: Only whole numbers from 1 to 99 count, after the non-digits are dropped.</para>
    /// <para>When to use: When the hire button is pressed.</para>
    /// <para>Expected outcome: The count, or null for anything else.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">What the field holds.</param>
    public static int? Count(string? text)
    {
        string digits = new([.. (text ?? string.Empty).Where(char.IsAsciiDigit)]);
        return int.TryParse(digits, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int count) && count is >= MercenaryPrices.MinCount and <= MercenaryPrices.MaxCount ? count : null;
    }

    /// <summary>Names what a raise would lack.</summary>
    /// <remarks>
    /// <para>Purpose: Shows "Not enough credits." and its kin under the type list when a raise does not fit.</para>
    /// <para>When to use: When the hire button is pressed.</para>
    /// <para>Expected outcome: The sentence, or null when the order fits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The panel's model.</param>
    /// <param name="option">The chosen type.</param>
    /// <param name="count">The count.</param>
    public static string? ShortageOf(HirePanelModel model, HireRaiseOption option, int count)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(option);
        return HireOrders.Shortage(model.Credits, option.Fee * count, option.UnitCost * count, model.CapacityLeft ?? 0);
    }

    /// <summary>Makes the edit that raises units.</summary>
    /// <remarks>
    /// <para>Purpose: One raise order for the chosen type and count.</para>
    /// <para>When to use: When the hire button is pressed and nothing is short.</para>
    /// <para>Expected outcome: The edit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The panel's model.</param>
    /// <param name="option">The chosen type.</param>
    /// <param name="count">The count.</param>
    public static SeatEdit Raise(HirePanelModel model, HireRaiseOption option, int count)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(option);
        return new PlaceHireEdit(HireKind.Raise, model.Cell, option.Type, count, null);
    }

    /// <summary>Makes the edit that rehires a Neutral unit.</summary>
    /// <remarks>
    /// <para>Purpose: One rehire order for the unit.</para>
    /// <para>When to use: When the hire button of a Neutral unit is pressed.</para>
    /// <para>Expected outcome: The edit. The host checks the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The panel's model.</param>
    /// <param name="unit">The unit.</param>
    public static SeatEdit Rehire(HirePanelModel model, UnitId unit)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new PlaceHireEdit(HireKind.Rehire, model.Cell, unit.Type, 1, unit);
    }

    /// <summary>Makes the edit that removes an order.</summary>
    /// <remarks>
    /// <para>Purpose: The host gives the order's credits back.</para>
    /// <para>When to use: When an order's remove button is pressed.</para>
    /// <para>Expected outcome: The edit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The order's row.</param>
    public static SeatEdit Remove(HireOrderRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return new RemoveHireEdit(row.Number);
    }
}
