using System.Text.RegularExpressions;
using AgentWars.Core.Production;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Tooltips;
using Godot;
using static AgentWars.Godot.Chrome.BuildPopupParts;

namespace AgentWars.Godot.Chrome;

/// <summary>The build queue of several hexes at once.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="MultiBuildModel"/> as <c>buildQueueMultiPopup.ts</c> does: a close control, the selected hexes' codes, the tech tiers, the total production, the template's cost and turns, the Build Queue title with an add control, one row for each template entry (a type list that says how many hexes can build each type, a count and a remove control) and Keep building for every hex. It shares its frame, lines, count field and controls with <see cref="BuildPopup"/> through <see cref="BuildPopupParts"/>.</para>
/// <para>When to use: The chrome builds one each time the template changes or a view arrives, and opens it in the popup layer.</para>
/// <para>Expected outcome: A panel 200 pixels wide. Every control raises an event, and the chrome writes the template to every hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MultiBuildPopup : PanelContainer
{
    /// <summary>Builds the popup.</summary>
    /// <remarks>
    /// <para>Purpose: Creates every part once from the model.</para>
    /// <para>When to use: When the popup opens or the template changes.</para>
    /// <para>Expected outcome: A popup that shows the template.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    public MultiBuildPopup(MultiBuildModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        Name = "MultiBuildPopup";
        Frame(this);
        var content = new VBoxContainer { Name = "Content" };
        content.AddThemeConstantOverride("separation", 0);
        content.AddChild(CloseRow(() => CloseRequested?.Invoke(), BuildPopupTexts.Close));
        content.AddChild(Gap(4f));
        content.AddChild(Line(Bolded(model.CodesText)));
        content.AddChild(Gap(6f));
        if (model.TechText is not null)
        {
            string[] words = model.TechText.Split(", ");
            content.AddChild(TechRow(words, model.TechIcons));
            content.AddChild(Gap(6f));
        }

        content.AddChild(Line($"[b]Production:[/b] {model.ProductionText}"));
        content.AddChild(Gap(6f));
        content.AddChild(Line($"[b]Queue:[/b] {model.QueueText}"));
        content.AddChild(Gap(6f));
        content.AddChild(Head(BuildPopupTexts.AddMultiRow, () => AddPressed?.Invoke()));
        content.AddChild(Gap(4f));
        var list = new VBoxContainer { Name = "Rows" };
        list.AddThemeConstantOverride("separation", 4);
        foreach (MultiBuildRow row in model.Rows)
        {
            list.AddChild(RowOf(row));
        }

        content.AddChild(list);
        content.AddChild(Gap(8f));
        content.AddChild(new HSeparator());
        content.AddChild(Gap(4f));
        content.AddChild(KeepBox(model.KeepBuilding, model.KeepEnabled, BuildPopupTexts.MultiKeepBuilding, on => KeepChanged?.Invoke(on)));
        AddChild(content);
    }

    /// <summary>Raised when the close control is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome closes the popup.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? CloseRequested;

    /// <summary>Raised when the add control is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome adds a row to the template.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? AddPressed;

    /// <summary>Raised when a row's type list changes.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome changes the template.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the row's index and the chosen item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int, QueueItem>? ItemChosen;

    /// <summary>Raised when a row's count is entered.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome changes the template.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the row's index and the corrected text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int, string>? CountEntered;

    /// <summary>Raised when a row's remove control is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome changes the template.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the row's index.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int>? RemovePressed;

    /// <summary>Raised when Keep building changes.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome sets it on every hex.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the new state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<bool>? KeepChanged;

    /// <summary>Marks the hex codes of the codes line bold.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes each code in bold and the count in plain text.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: Each parenthesised code is bold, and the trailing count is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The codes line.</param>
    private static string Bolded(string text)
    {
        int split = text.LastIndexOf(" (", StringComparison.Ordinal);
        if (split < 0)
        {
            return text;
        }

        return Regex.Replace(text[..split], @"\([^)]*\)", match => $"[b]{match.Value}[/b]") + text[split..];
    }

    /// <summary>Builds one template row.</summary>
    /// <remarks>
    /// <para>Purpose: A type list, a count field and a remove control.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: The row, wired to the events.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private HBoxContainer RowOf(MultiBuildRow row)
    {
        var box = new HBoxContainer { Name = $"Row{row.Index}" };
        box.AddThemeConstantOverride("separation", 6);
        var type = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None, FitToLongestItem = false, ClipText = true };
        type.AddThemeFontSizeOverride("font_size", 11);
        foreach (MultiBuildOption option in row.Options)
        {
            type.AddItem(option.Label);
        }

        type.Select(Math.Max(0, row.Options.ToList().FindIndex(option => option.Item == row.Item)));
        type.SetTip(() => TipText.Plain(BuildPopupTexts.ItemTip(row.Options[type.Selected].Item) + " " + BuildPopupTexts.MultiTypeList));
        type.ItemSelected += index => ItemChosen?.Invoke(row.Index, row.Options[(int)index].Item);
        box.AddChild(type);
        box.AddChild(CountField(row.Count, BuildPopupTexts.MultiCountField, text => CountEntered?.Invoke(row.Index, text)));
        box.AddChild(RemoveButton(BuildPopupTexts.RemoveMultiRow, () => RemovePressed?.Invoke(row.Index)));
        return box;
    }
}
