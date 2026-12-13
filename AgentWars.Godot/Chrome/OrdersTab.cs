using System.Collections.Immutable;
using AgentWars.Core.Units;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The Orders tab's list of queued orders.</summary>
/// <remarks>
/// <para>Purpose: Draws <see cref="OrderRows"/>: a heading for each of the four groups that has rows, and one row for each order with the origin flag, the unit's name, its detail ("→ code · distance · note") and a cancel control. A press on the row selects its unit. It decides nothing: presses leave as events.</para>
/// <para>When to use: The console frame holds one and calls <see cref="Show"/> when the orders change.</para>
/// <para>Expected outcome: "No orders queued" when every group is empty. The list is built again only when its content differs from what it shows.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class OrdersTab : VBoxContainer
{
    /// <summary>A text that identifies what the list shows, so equal content is not built again.</summary>
    private string _key = string.Empty;

    /// <summary>Raised when a row is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome selects the row's unit.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<UnitId>? RowPressed;

    /// <summary>Raised when a row's cancel control is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The order input cancels the march or drops the draft.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<OrderRow>? CancelPressed;

    /// <summary>Shows the groups of order rows.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the headings and rows, unless the content is the same as before.</para>
    /// <para>When to use: After each view and each change of the drafts.</para>
    /// <para>Expected outcome: The list matches the groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groups">The groups from <see cref="OrderRows.Of"/>.</param>
    /// <param name="atlas">The flag index.</param>
    public void Show(ImmutableArray<ImmutableArray<OrderRow>> groups, FlagAtlas atlas)
    {
        string key = string.Join('|', groups.SelectMany(rows => rows).Select(row => $"{row.Group}:{row.Unit}:{row.Detail}:{row.IsDraft}"));
        if (string.Equals(key, _key, StringComparison.Ordinal))
        {
            return;
        }

        _key = key;
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        if (OrderRows.CountOf(groups) == 0)
        {
            var none = new Label { Text = "No orders queued" };
            none.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            AddChild(none);
            return;
        }

        for (int index = 0; index < groups.Length; index++)
        {
            if (groups[index].IsEmpty)
            {
                continue;
            }

            var heading = new Label { Text = OrderRows.HeadingOf((OrderGroup)index) };
            heading.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            AddChild(heading);
            foreach (OrderRow row in groups[index])
            {
                AddChild(RowOf(row, atlas));
            }
        }
    }

    /// <summary>Builds the row of one order.</summary>
    /// <remarks>
    /// <para>Purpose: A button that selects the unit, with the flag, the name and the detail inside it, and a cancel control beside it.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: One row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="atlas">The flag index.</param>
    private HBoxContainer RowOf(OrderRow row, FlagAtlas atlas)
    {
        var box = new HBoxContainer { Name = "Order" };
        box.AddThemeConstantOverride("separation", 6);
        var pick = new Button { Flat = true, Alignment = HorizontalAlignment.Left, SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None, ClipText = true, Text = $"{row.UnitName}  {row.Detail}", TooltipText = $"{row.UnitName} {row.Detail}" };
        pick.Pressed += () => RowPressed?.Invoke(row.Unit);
        var flag = new OriginFlag();
        flag.Show(atlas, row.OriginCode);
        var cancel = new Button { Icon = ChromeIcons.Cross, FocusMode = FocusModeEnum.None, TooltipText = "Cancel this order", Name = "Cancel" };
        cancel.Pressed += () => CancelPressed?.Invoke(row);
        box.AddChild(flag);
        box.AddChild(pick);
        box.AddChild(cancel);
        return box;
    }
}
