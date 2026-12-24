using AgentWars.Presentation.Build;
using AgentWars.Presentation.Tooltips;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The controls that the single-hex and multi-hex build popups share.</summary>
/// <remarks>
/// <para>Purpose: Both popups have the same frame, text lines, gaps, count field, add and remove controls and Keep building box, so they are made in one place and cannot drift apart.</para>
/// <para>When to use: By <see cref="BuildPopup"/> and <see cref="MultiBuildPopup"/>.</para>
/// <para>Expected outcome: Controls in the reference's style.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BuildPopupParts
{
    /// <summary>The width of every build popup, in pixels.</summary>
    public const float Width = 200f;

    /// <summary>The width of a popup that has tabs or hires, in pixels.</summary>
    public const float WideWidth = 280f;

    /// <summary>The width of the text inside the frame.</summary>
    public const float InnerWidth = Width - 16f;

    /// <summary>Gives a popup its frame.</summary>
    /// <remarks>
    /// <para>Purpose: The panel color, border, padding and shadow of the reference's popups.</para>
    /// <para>When to use: In a popup's constructor.</para>
    /// <para>Expected outcome: The popup is 200 pixels wide at least, with the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="popup">The popup.</param>
    /// <param name="width">The popup's width.</param>
    public static void Frame(PanelContainer popup, float width = Width)
    {
        popup.CustomMinimumSize = new Vector2(width, 0f);
        popup.AddToGroup(ButtonFloor.PopupGroup);
        var frame = ChromeTheme.PanelBox(2, margins: PanelMargins.All(ChromeMetrics.CompactInset), shadow: new PanelShadow(new Color(0f, 0f, 0f, 0.35f), 4, new Vector2(0f, 2f)));
        popup.AddThemeStyleboxOverride("panel", frame);
    }

    /// <summary>Makes the top row with the close control at its right end.</summary>
    /// <remarks>
    /// <para>Purpose: Every popup closes from its upper-right corner, level with its tabs when it has them, as the owner asked over the reference's close at the left.</para>
    /// <para>When to use: First in a popup's column.</para>
    /// <para>Expected outcome: A row with the tabs, or a spacer, filling the left and the close button at the right.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="closed">What the control does.</param>
    /// <param name="tip">The close control's tip.</param>
    /// <param name="tabs">The popup's tab bar, or null when it has none.</param>
    public static HBoxContainer CloseRow(Action closed, string tip, Control? tabs = null)
    {
        Button close = StackCallout.SquareButton("\u00d7", "Close");
        close.SetTip(tip);
        close.Pressed += closed;
        close.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        var row = new HBoxContainer { Name = "TopRow" };
        Control left = tabs ?? new Control();
        left.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(left);
        row.AddChild(close);
        return row;
    }

    /// <summary>Makes the title row with its add control.</summary>
    /// <remarks>
    /// <para>Purpose: The Build Queue title and the add control.</para>
    /// <para>When to use: Above the rows.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tip">The add control's tip.</param>
    /// <param name="added">What the control does.</param>
    public static HBoxContainer Head(string tip, Action added)
    {
        var head = new HBoxContainer { Name = "Head" };
        var title = new Label { Text = BuildPopupTexts.QueueTitle, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        title.AddThemeFontSizeOverride("font_size", 13);
        head.AddChild(title);
        Button add = StackCallout.SquareButton("+", "Add");
        add.SetTip(tip);
        add.Pressed += added;
        head.AddChild(add);
        return head;
    }

    /// <summary>Makes a count field.</summary>
    /// <remarks>
    /// <para>Purpose: Two digits at most, corrected to 1 to 99 and sent on Enter or when the field loses focus.</para>
    /// <para>When to use: In each queue row.</para>
    /// <para>Expected outcome: The field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The count to show.</param>
    /// <param name="tip">The field's tip.</param>
    /// <param name="entered">What is done with the corrected text.</param>
    public static LineEdit CountField(int count, string tip, Action<string> entered)
    {
        var field = new LineEdit { Text = count.ToString(System.Globalization.CultureInfo.InvariantCulture), MaxLength = 2, Alignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(40f, 0f), Name = "Count" };
        field.AddThemeFontSizeOverride("font_size", 11);
        field.SetTip(tip);
        field.TextChanged += text =>
        {
            string clean = new([.. text.Where(char.IsAsciiDigit)]);
            if (!string.Equals(clean, text, StringComparison.Ordinal))
            {
                int caret = field.CaretColumn;
                field.Text = clean;
                field.CaretColumn = Math.Min(caret, clean.Length);
            }
        };
        // Enter and the loss of focus that follows it would send the same count twice, so only a count not yet sent goes out.
        string sent = field.Text;
        void Send(string text)
        {
            string clean = Enter(field, text);
            if (!string.Equals(clean, sent, StringComparison.Ordinal))
            {
                sent = clean;
                entered(clean);
            }
        }

        field.TextSubmitted += Send;
        // Focus is also lost while the popup layer takes the popup away, when the layer cannot take a new child, and a sent count
        // draws the popup again, so the count goes out after the current frame's work.
        field.FocusExited += () =>
        {
            string text = field.Text;
            Callable.From(() => Send(text)).CallDeferred();
        };
        return field;
    }

    /// <summary>Makes a row's remove control.</summary>
    /// <remarks>
    /// <para>Purpose: The small x of each row.</para>
    /// <para>When to use: In each queue row.</para>
    /// <para>Expected outcome: The button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tip">The control's tip.</param>
    /// <param name="removed">What the control does.</param>
    public static Button RemoveButton(string tip, Action removed)
    {
        Button remove = StackCallout.SquareButton("x", "Remove");
        // The button keeps its own square size in the middle of the row and does not stretch to the row's height, so it matches the add and close buttons.
        remove.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        remove.SetTip(tip);
        remove.Pressed += removed;
        return remove;
    }

    /// <summary>Makes the Keep building box.</summary>
    /// <remarks>
    /// <para>Purpose: The same box with its own tip and state.</para>
    /// <para>When to use: Under the rows.</para>
    /// <para>Expected outcome: The box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ticked">Whether it is ticked.</param>
    /// <param name="enabled">Whether it can change.</param>
    /// <param name="tip">The tip.</param>
    /// <param name="changed">What a change does.</param>
    public static CheckBox KeepBox(bool ticked, bool enabled, string tip, Action<bool> changed)
    {
        var keep = new CheckBox { Text = BuildPopupTexts.KeepLabel, ButtonPressed = ticked, Disabled = !enabled, FocusMode = Control.FocusModeEnum.None };
        keep.AddThemeFontSizeOverride("font_size", 12);
        keep.SetTip(tip);
        keep.Toggled += on => changed(on);
        return keep;
    }

    /// <summary>Makes the Tech line.</summary>
    /// <remarks>
    /// <para>Purpose: A bold "Tech:" then each tier's icon and word, as <c>formatTechTierHtml</c> writes them.</para>
    /// <para>When to use: Under the hex name, when the match awards tech.</para>
    /// <para>Expected outcome: One row of the label and the tiers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="words">The tier words, such as "Basic".</param>
    /// <param name="icons">The tier icons, in the same order.</param>
    public static HBoxContainer TechRow(IReadOnlyList<string> words, IReadOnlyList<TipIcon> icons)
    {
        var row = new HBoxContainer { Name = "Tech" };
        row.AddThemeConstantOverride("separation", 4);
        var label = new Label { Text = "Tech:" };
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        label.AddThemeFontSizeOverride("font_size", 12);
        row.AddChild(label);
        for (int index = 0; index < words.Count; index++)
        {
            if (TipPictures.Of(icons[index]) is { } texture)
            {
                row.AddChild(new TextureRect { Texture = texture, CustomMinimumSize = new Vector2(14f, 14f), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore });
            }

            var word = new Label { Text = words[index] + (index < words.Count - 1 ? "," : string.Empty) };
            word.AddThemeFontSizeOverride("font_size", 12);
            row.AddChild(word);
        }

        return row;
    }

    /// <summary>Corrects a count field.</summary>
    /// <remarks>
    /// <para>Purpose: The field shows the corrected count the player sees sent, as <c>readSanitizedBuildCount</c> does.</para>
    /// <para>When to use: When Enter is pressed or the field loses focus.</para>
    /// <para>Expected outcome: The field holds 1 to 99, which is returned.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="field">The field.</param>
    /// <param name="text">What it held.</param>
    /// <returns>The corrected count.</returns>
    private static string Enter(LineEdit field, string text)
    {
        string clean = BuildPopupTexts.SanitizeCount(text);
        if (!string.Equals(field.Text, clean, StringComparison.Ordinal))
        {
            field.Text = clean;
        }

        return clean;
    }

    /// <summary>Makes a line of text with bold parts.</summary>
    /// <remarks>
    /// <para>Purpose: The popup's lines mix a bold label with plain text.</para>
    /// <para>When to use: By the summary lines.</para>
    /// <para>Expected outcome: A wrapped label as wide as the popup's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bbcode">The text with [b] marks.</param>
    public static RichTextLabel Line(string bbcode)
    {
        var label = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(InnerWidth, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("normal_font_size", 12);
        label.AddThemeFontSizeOverride("bold_font_size", 12);
        label.AddThemeFontOverride("bold_font", ChromeTheme.SemiBold);
        label.AddThemeColorOverride("default_color", ChromeTheme.ToColor(ChromeColors.Text));
        label.AppendText(bbcode);
        return label;
    }

    /// <summary>Makes the caption line of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The bold code, then the place's name with the flag of each country, as the reference's flagged caption.</para>
    /// <para>When to use: By the build popup and the hire panel for their first line.</para>
    /// <para>Expected outcome: A wrapped label, or null when there is neither a code nor a name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="code">The hex's code, or null.</param>
    /// <param name="naming">The plain name, used when the runs are empty.</param>
    /// <param name="runs">The caption's runs.</param>
    /// <param name="atlas">The atlas that picks the flags, or null for none.</param>
    public static RichTextLabel? Caption(string? code, string? naming, System.Collections.Immutable.ImmutableArray<TipRun> runs, FlagAtlas? atlas)
    {
        if (code is null && runs.IsDefaultOrEmpty && string.IsNullOrWhiteSpace(naming))
        {
            return null;
        }

        RichTextLabel label = Line(string.Empty);
        if (code is not null)
        {
            label.PushBold();
            label.AddText($"({code}) ");
            label.Pop();
        }

        if (runs.IsDefaultOrEmpty)
        {
            label.AddText(naming ?? string.Empty);
            return label;
        }

        foreach (TipRun run in runs)
        {
            if (run.FlagCode is not null && atlas is not null)
            {
                label.AddImage(TipPictures.Flag(atlas, run.FlagCode), TipPictures.ChipWidth, TipPictures.ChipHeight, null, InlineAlignment.Center);
                label.AddText(" ");
            }

            if (run.Style == TipRunStyle.Bold)
            {
                label.PushBold();
                label.AddText(run.Text);
                label.Pop();
            }
            else
            {
                label.AddText(run.Text);
            }
        }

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
    public static Label Note(string text)
    {
        var label = ChromeLabels.Make(text, 11, ChromeColors.MutedText);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(InnerWidth, 0f);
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
    public static Control Gap(float height) => new() { CustomMinimumSize = new Vector2(0f, height), MouseFilter = Control.MouseFilterEnum.Ignore };
}
