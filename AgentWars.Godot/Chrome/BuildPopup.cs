using AgentWars.Core.Production;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;
using static AgentWars.Godot.Chrome.BuildPopupParts;

namespace AgentWars.Godot.Chrome;

/// <summary>The build queue of one hex.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="BuildPopupModel"/> as <c>buildQueuePopup.ts</c> does: a close control, the hex's code and name, its tech, production and queue lines, the paused note, then the Build Queue title with an add control, one row for each entry (a type list, a count and a remove control) and Keep building. A hex that cannot build shows its reason instead, and a hex the seat does not control shows the summary only. It decides nothing: every control raises an event.</para>
/// <para>When to use: The chrome builds one each time the popup opens or a new view arrives, and opens it in the popup layer.</para>
/// <para>Expected outcome: A panel 200 pixels wide. A count is sent when Enter is pressed or the field loses focus.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BuildPopup : PanelContainer
{
    /// <summary>The model that the popup was built from.</summary>
    private readonly BuildPopupModel _model;

    /// <summary>Builds the popup.</summary>
    /// <remarks>
    /// <para>Purpose: Creates every part once from the model.</para>
    /// <para>When to use: When a marker opens the popup or a new view changes it.</para>
    /// <para>Expected outcome: A popup that shows the hex's queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    /// <param name="hire">The hex's hiring, or null when the popup has no Hire tab.</param>
    /// <param name="tab">The tab to show when there is a Hire tab.</param>
    public BuildPopup(BuildPopupModel model, HirePanelModel? hire = null, BuildPopupTab tab = BuildPopupTab.Build)
    {
        ArgumentNullException.ThrowIfNull(model);
        _model = model;
        Name = "BuildPopup";
        Frame(this, hire is null ? Width : WideWidth);
        var content = new VBoxContainer { Name = "Content" };
        content.AddThemeConstantOverride("separation", 0);
        content.AddChild(CloseRow(() => CloseRequested?.Invoke()));
        content.AddChild(Gap(4f));
        if (hire is not null)
        {
            content.AddChild(TabBar(tab));
            content.AddChild(Gap(8f));
        }

        if (hire is not null && tab == BuildPopupTab.Hire)
        {
            var panel = new HirePanel(hire);
            panel.EditMade += edit => HireEdit?.Invoke(edit);
            content.AddChild(panel);
        }
        else
        {
            AddSummary(content);
            if (model.ShowsQueue)
            {
                AddQueue(content);
            }
            else if (model.Controlled)
            {
                content.AddChild(Note(model.NoBuildReason ?? "This hex cannot build units."));
            }
        }

        AddChild(content);
    }

    /// <summary>Raised when a hire order is placed or removed in the Hire tab.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome sends the edit to the host.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for each edit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<AgentWars.Core.Edits.SeatEdit>? HireEdit;

    /// <summary>Raised when the other tab is picked.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome remembers the tab and draws the popup again.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the tab that was picked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<BuildPopupTab>? TabChosen;

    /// <summary>Makes the Build and Hire tabs.</summary>
    /// <remarks>
    /// <para>Purpose: A hex that builds and hires shows one tab at a time.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A tab bar with the chosen tab marked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab to mark.</param>
    private PopupTabBar TabBar(BuildPopupTab tab)
    {
        var bar = new PopupTabBar();
        bar.Add("Build", BuildPopupTexts.BuildTab);
        bar.Add(HireTexts.Hire, BuildPopupTexts.HireTab);
        bar.Choose((int)tab);
        bar.Chosen += index => TabChosen?.Invoke((BuildPopupTab)index);
        return bar;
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
    /// <para>Purpose: The chrome sends the host the new queue.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? AddPressed;

    /// <summary>Raised when a row's type list changes.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome sends the host the new queue.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the row's index and the chosen item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int, QueueItem>? ItemChosen;

    /// <summary>Raised when a row's count is entered.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome sends the host the new queue.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the row's index and the field's text, when Enter is pressed or the field loses focus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int, string>? CountEntered;

    /// <summary>Raised when a row's remove control is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome sends the host the new queue.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the row's index.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int>? RemovePressed;

    /// <summary>Raised when Keep building changes.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome sends the host the edit.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the new state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<bool>? KeepChanged;

    /// <summary>Adds the hex's caption and its production lines.</summary>
    /// <remarks>
    /// <para>Purpose: The part that every build popup shows, whether the seat controls the hex or not.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: The code and name, the tech line, the production line, the queue line and the paused note, each followed by a half-line gap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The column.</param>
    private void AddSummary(VBoxContainer content)
    {
        string head = (_model.Code is { } code ? $"[b]({code})[/b] " : string.Empty) + (_model.Naming ?? string.Empty);
        if (head.Trim().Length > 0)
        {
            content.AddChild(Line(head));
            content.AddChild(Gap(6f));
        }

        if (_model.TechText is { } tech && _model.TechIcon is { } icon)
        {
            content.AddChild(TechRow([tech], [icon]));
            content.AddChild(Gap(6f));
        }

        content.AddChild(Line($"[b]Production (Build):[/b] {_model.ProductionText}"));
        content.AddChild(Gap(6f));
        content.AddChild(Line($"[b]Queue:[/b] {_model.QueueText}"));
        content.AddChild(Gap(6f));
        if (_model.PausedNote is { } note)
        {
            content.AddChild(Note(note));
        }
    }

    /// <summary>Adds the queue editor.</summary>
    /// <remarks>
    /// <para>Purpose: The title with its add control, the rows and Keep building.</para>
    /// <para>When to use: By the constructor, for a hex the seat controls that can build.</para>
    /// <para>Expected outcome: The editor is in the column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The column.</param>
    private void AddQueue(VBoxContainer content)
    {
        content.AddChild(Head(BuildPopupTexts.AddRow, () => AddPressed?.Invoke()));
        content.AddChild(Gap(4f));
        var list = new VBoxContainer { Name = "Rows" };
        list.AddThemeConstantOverride("separation", 4);
        foreach (BuildRow row in _model.Rows)
        {
            list.AddChild(RowOf(row));
        }

        content.AddChild(list);
        content.AddChild(Gap(8f));
        content.AddChild(new HSeparator());
        content.AddChild(Gap(4f));
        CheckBox keep = KeepBox(_model.KeepBuilding, _model.KeepEnabled, BuildPopupTexts.KeepBuilding, on => KeepChanged?.Invoke(on));
        content.AddChild(keep);
    }

    /// <summary>Builds one queue row.</summary>
    /// <remarks>
    /// <para>Purpose: A type list, a count field and a remove control.</para>
    /// <para>When to use: By <see cref="AddQueue"/>.</para>
    /// <para>Expected outcome: The row, wired to the events.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private HBoxContainer RowOf(BuildRow row)
    {
        var box = new HBoxContainer { Name = $"Row{row.Index}" };
        box.AddThemeConstantOverride("separation", 6);
        var type = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None, FitToLongestItem = false, ClipText = true };
        type.AddThemeFontSizeOverride("font_size", 11);
        foreach (QueueItem item in row.Options)
        {
            type.AddItem(BuildPopupTexts.ItemLabel(item));
        }

        int shown = Math.Max(0, row.Options.IndexOf(row.Item));
        type.Select(shown);
        type.SetTip(() => TipText.Plain(BuildPopupTexts.ItemTip(row.Options[type.Selected]) + " " + BuildPopupTexts.TypeList));
        type.ItemSelected += index => ItemChosen?.Invoke(row.Index, row.Options[(int)index]);
        box.AddChild(type);
        box.AddChild(CountField(row.Count, BuildPopupTexts.CountField, text => CountEntered?.Invoke(row.Index, text)));
        Button remove = RemoveButton(BuildPopupTexts.RemoveRow, () => RemovePressed?.Invoke(row.Index));
        box.AddChild(remove);
        return box;
    }
}
