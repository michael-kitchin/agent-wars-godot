using AgentWars.Core.Edits;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;
using static AgentWars.Godot.Chrome.BuildPopupParts;

namespace AgentWars.Godot.Chrome;

/// <summary>The hiring part of a popup.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="HirePanelModel"/> as <c>hirePanel.ts</c> does: the hex's code and place, its tech tier, the production left to raise units, a note when hiring is shut, a type list with a count and a Hire button, the Neutral units that can be rehired, and the hire queue with a remove button for each order. Only the buttons make edits, and a raise that does not fit shows its shortage under the type list instead of an edit.</para>
/// <para>When to use: A popup puts one inside itself, under the close row, and under a tab when the hex can also build.</para>
/// <para>Expected outcome: A column of the popup's width. It raises <see cref="EditMade"/> for each order placed or removed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class HirePanel : VBoxContainer
{
    /// <summary>The model that the panel was built from.</summary>
    private readonly HirePanelModel _model;

    /// <summary>The label that shows a shortage under the type list.</summary>
    private readonly Label _shortage;

    /// <summary>Builds the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Creates every part once from the model.</para>
    /// <para>When to use: When the popup opens or a view arrives.</para>
    /// <para>Expected outcome: A panel that shows the hex's hiring.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The panel's model.</param>
    public HirePanel(HirePanelModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        _model = model;
        Name = "HirePanel";
        AddThemeConstantOverride("separation", 0);
        _shortage = Note(string.Empty);
        _shortage.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.ErrorText));
        _shortage.Visible = false;
        AddCaption();
        if (model.CapacityText is { } capacity)
        {
            AddChild(Line($"[b]{HireTexts.CapacityLabel}:[/b] {capacity}"));
            AddChild(Gap(6f));
        }

        if (model.Shortage is { } sentence)
        {
            Label shortage = Note(sentence);
            shortage.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.ErrorText));
            AddChild(shortage);
            AddChild(Gap(6f));
        }

        if (model.Unavailable is { } unavailable)
        {
            AddChild(Note(unavailable));
        }

        if (!model.Options.IsEmpty)
        {
            AddRaise();
        }
        else if (model.RaiseBlocked is { } blocked)
        {
            AddChild(Note(blocked));
        }

        AddRehires();
        AddOrders();
    }

    /// <summary>Raised when an order is placed or removed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome sends the edit to the host.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for each press that makes an edit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SeatEdit>? EditMade;

    /// <summary>Adds the code and the place.</summary>
    /// <remarks>
    /// <para>Purpose: The first lines of the panel, as the build popup has them.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: The caption, then the tech tier, each followed by a gap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void AddCaption()
    {
        string head = (_model.Code is { } code ? $"[b]({code})[/b] " : string.Empty) + (_model.Naming ?? string.Empty);
        if (head.Trim().Length > 0)
        {
            AddChild(Line(head));
            AddChild(Gap(6f));
        }

        if (_model.TechText is { } tech && _model.TechIcon is { } icon)
        {
            AddChild(TechRow([tech], [icon]));
            AddChild(Gap(6f));
        }
    }

    /// <summary>Adds the type list, the count and the Hire button.</summary>
    /// <remarks>
    /// <para>Purpose: Raises mercenaries of the chosen type on this hex.</para>
    /// <para>When to use: By the constructor, when some type can be raised.</para>
    /// <para>Expected outcome: A row, with the shortage label above it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void AddRaise()
    {
        AddChild(_shortage);
        var row = new HBoxContainer { Name = "Raise" };
        row.AddThemeConstantOverride("separation", 6);
        var type = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None, ClipText = true };
        type.AddThemeFontSizeOverride("font_size", 11);
        foreach (HireRaiseOption option in _model.Options)
        {
            type.AddItem(option.Label);
        }

        type.SetTip(HireTexts.TypeTip);
        type.ItemSelected += _ => _shortage.Visible = false;
        var count = new LineEdit { Text = "1", MaxLength = 2, Alignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(40f, 0f), Name = "Count" };
        count.AddThemeFontSizeOverride("font_size", 11);
        count.SetTip(HireTexts.CountTip);
        count.TextChanged += text =>
        {
            string clean = new([.. text.Where(char.IsAsciiDigit)]);
            if (!string.Equals(clean, text, StringComparison.Ordinal))
            {
                count.Text = clean;
                count.CaretColumn = clean.Length;
            }

            _shortage.Visible = false;
        };
        Button hire = HireButton();
        hire.Pressed += () => PlaceRaise(type.Selected, count.Text);
        row.AddChild(type);
        row.AddChild(count);
        row.AddChild(hire);
        AddChild(row);
    }

    /// <summary>Places a raise, or shows what it lacks.</summary>
    /// <remarks>
    /// <para>Purpose: The reference checks credits and capacity before it asks the host.</para>
    /// <para>When to use: When the Hire button of the type list is pressed.</para>
    /// <para>Expected outcome: An edit, or the shortage under the type list, or nothing for a bad count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The chosen type's index.</param>
    /// <param name="text">What the count field holds.</param>
    private void PlaceRaise(int index, string text)
    {
        if (HireChange.Count(text) is not { } count || index < 0 || index >= _model.Options.Length)
        {
            return;
        }

        HireRaiseOption option = _model.Options[index];
        if (HireChange.ShortageOf(_model, option, count) is { } missing)
        {
            _shortage.Text = missing;
            _shortage.Visible = true;
            return;
        }

        EditMade?.Invoke(HireChange.Raise(_model, option, count));
    }

    /// <summary>Adds the Neutral units that can be rehired.</summary>
    /// <remarks>
    /// <para>Purpose: Each is a line with a Hire button.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A titled section, or nothing when no unit is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void AddRehires()
    {
        if (_model.Rehires.IsEmpty)
        {
            return;
        }

        AddChild(Heading(HireTexts.RehireTitle));
        foreach (HireRehireRow rehire in _model.Rehires)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            row.AddChild(Label(rehire.Label));
            Button hire = HireButton();
            hire.Pressed += () => EditMade?.Invoke(HireChange.Rehire(_model, rehire.Unit));
            row.AddChild(hire);
            AddChild(row);
        }
    }

    /// <summary>Adds the seat's orders on this hex.</summary>
    /// <remarks>
    /// <para>Purpose: Each is a line with a remove button.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A titled section, or nothing when there is no order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void AddOrders()
    {
        if (_model.Orders.IsEmpty)
        {
            return;
        }

        AddChild(Gap(6f));
        AddChild(Heading(HireTexts.QueueTitle));
        foreach (HireOrderRow order in _model.Orders)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            row.AddChild(Label(order.Label));
            row.AddChild(RemoveButton(HireTexts.RemoveTip, () => EditMade?.Invoke(HireChange.Remove(order))));
            if (order != _model.Orders[0])
            {
                AddChild(Gap(6f));
            }

            AddChild(row);
        }
    }

    /// <summary>Makes a section title.</summary>
    /// <remarks>
    /// <para>Purpose: The titles of the Neutral units and the hire queue look like the Build Queue title.</para>
    /// <para>When to use: By the sections.</para>
    /// <para>Expected outcome: A semi-bold label with a gap under it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The title.</param>
    private static VBoxContainer Heading(string text)
    {
        var box = new VBoxContainer();
        var title = new Label { Text = text };
        title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        title.AddThemeFontSizeOverride("font_size", 13);
        box.AddChild(title);
        box.AddChild(Gap(6f));
        return box;
    }

    /// <summary>Makes the text of a row, which wraps.</summary>
    /// <remarks>
    /// <para>Purpose: A long name or price wraps instead of pushing the button out.</para>
    /// <para>When to use: In the rows of Neutral units and of orders.</para>
    /// <para>Expected outcome: A label that takes the space the button leaves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static Label Label(string text)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(190f, 0f) };
        label.AddThemeFontSizeOverride("font_size", 12);
        return label;
    }

    /// <summary>Makes a Hire button.</summary>
    /// <remarks>
    /// <para>Purpose: The same small button in each row.</para>
    /// <para>When to use: By the raise row and the rehire rows.</para>
    /// <para>Expected outcome: The button, with its tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Button HireButton()
    {
        var button = new Button { Text = HireTexts.Hire, FocusMode = FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", 11);
        button.SetTip(HireTexts.SubmitTip);
        return button;
    }
}
