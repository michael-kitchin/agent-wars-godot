using AgentWars.Core.Production;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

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
    /// <summary>The width of every build popup, in pixels.</summary>
    public const float Width = 200f;

    /// <summary>The width of the text inside the frame.</summary>
    private const float InnerWidth = Width - 16f;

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
    public BuildPopup(BuildPopupModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        _model = model;
        Name = "BuildPopup";
        CustomMinimumSize = new Vector2(Width, 0f);
        var frame = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginLeft = 8f, ContentMarginRight = 8f, ContentMarginTop = 5.6f, ContentMarginBottom = 5.6f, ShadowColor = new Color(0f, 0f, 0f, 0.35f), ShadowSize = 4, ShadowOffset = new Vector2(0f, 2f) };
        frame.SetBorderWidthAll(1);
        frame.SetCornerRadiusAll(2);
        AddThemeStyleboxOverride("panel", frame);
        var content = new VBoxContainer { Name = "Content" };
        content.AddThemeConstantOverride("separation", 0);
        Button close = StackCallout.SquareButton("×", "Close");
        close.SetTip(BuildPopupTexts.Close);
        close.Pressed += () => CloseRequested?.Invoke();
        var closeRow = new HBoxContainer();
        closeRow.AddChild(close);
        content.AddChild(closeRow);
        content.AddChild(Gap(4f));
        AddSummary(content);
        if (model.ShowsQueue)
        {
            AddQueue(content);
        }
        else if (model.Controlled)
        {
            content.AddChild(Note(model.NoBuildReason ?? "This hex cannot build units."));
        }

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

        if (_model.TechText is { } tech && _model.TechIcon is { } icon && TipPictures.Of(icon) is { } texture)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 4);
            row.AddChild(new TextureRect { Texture = texture, CustomMinimumSize = new Vector2(14f, 14f), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore });
            row.AddChild(Line(tech));
            content.AddChild(row);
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
        var head = new HBoxContainer { Name = "Head" };
        var title = new Label { Text = BuildPopupTexts.QueueTitle, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        title.AddThemeFontSizeOverride("font_size", 13);
        head.AddChild(title);
        Button add = StackCallout.SquareButton("+", "Add");
        add.SetTip(BuildPopupTexts.AddRow);
        add.Pressed += () => AddPressed?.Invoke();
        head.AddChild(add);
        content.AddChild(head);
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
        var keep = new CheckBox { Text = BuildPopupTexts.KeepLabel, ButtonPressed = _model.KeepBuilding, Disabled = !_model.KeepEnabled, FocusMode = FocusModeEnum.None };
        keep.AddThemeFontSizeOverride("font_size", 12);
        keep.SetTip(BuildPopupTexts.KeepBuilding);
        keep.Toggled += on => KeepChanged?.Invoke(on);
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
        var count = new LineEdit { Text = row.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), MaxLength = 2, Alignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(40f, 0f), Name = "Count" };
        count.AddThemeFontSizeOverride("font_size", 11);
        count.SetTip(BuildPopupTexts.CountField);
        count.TextChanged += text =>
        {
            string clean = new([.. text.Where(char.IsAsciiDigit)]);
            if (!string.Equals(clean, text, StringComparison.Ordinal))
            {
                int caret = count.CaretColumn;
                count.Text = clean;
                count.CaretColumn = Math.Min(caret, clean.Length);
            }
        };
        count.TextSubmitted += text => EnterCount(count, row.Index, text);
        count.FocusExited += () => EnterCount(count, row.Index, count.Text);
        box.AddChild(count);
        Button remove = StackCallout.SquareButton("x", "Remove");
        remove.SetTip(BuildPopupTexts.RemoveRow);
        remove.Pressed += () => RemovePressed?.Invoke(row.Index);
        box.AddChild(remove);
        return box;
    }

    /// <summary>Corrects a count field and raises the entry.</summary>
    /// <remarks>
    /// <para>Purpose: The field shows the corrected count the player sees sent, as <c>readSanitizedBuildCount</c> does.</para>
    /// <para>When to use: When Enter is pressed or the field loses focus.</para>
    /// <para>Expected outcome: The field holds 1 to 99, and <see cref="CountEntered"/> is raised with it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="field">The field.</param>
    /// <param name="row">The row's index.</param>
    /// <param name="text">What it held.</param>
    private void EnterCount(LineEdit field, int row, string text)
    {
        string clean = BuildPopupTexts.SanitizeCount(text);
        if (!string.Equals(field.Text, clean, StringComparison.Ordinal))
        {
            field.Text = clean;
        }

        CountEntered?.Invoke(row, clean);
    }

    /// <summary>Makes a line of text with bold parts.</summary>
    /// <remarks>
    /// <para>Purpose: The popup's lines mix a bold label with plain text.</para>
    /// <para>When to use: By the summary lines.</para>
    /// <para>Expected outcome: A wrapped label as wide as the popup's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bbcode">The text with [b] marks.</param>
    private static RichTextLabel Line(string bbcode)
    {
        var label = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(InnerWidth, 0f), MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("normal_font_size", 12);
        label.AddThemeFontSizeOverride("bold_font_size", 12);
        label.AddThemeFontOverride("bold_font", ChromeTheme.SemiBold);
        label.AddThemeColorOverride("default_color", ChromeTheme.ToColor(ChromeColors.Text));
        label.AppendText(bbcode);
        return label;
    }

    /// <summary>Makes a muted note.</summary>
    /// <remarks>
    /// <para>Purpose: The paused note and the reason a hex cannot build, in the reference's smaller muted text.</para>
    /// <para>When to use: By the summary and the no-build notice.</para>
    /// <para>Expected outcome: A wrapped label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static Label Note(string text)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(InnerWidth, 0f) };
        label.AddThemeFontSizeOverride("font_size", 11);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        return label;
    }

    /// <summary>Makes a vertical gap.</summary>
    /// <remarks>
    /// <para>Purpose: Spacing between the lines.</para>
    /// <para>When to use: By the builders.</para>
    /// <para>Expected outcome: An empty control of that height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="height">The height in pixels.</param>
    private static Control Gap(float height) => new() { CustomMinimumSize = new Vector2(0f, height), MouseFilter = MouseFilterEnum.Ignore };
}
