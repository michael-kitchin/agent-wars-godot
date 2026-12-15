using AgentWars.Presentation.Messages;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The body of a Message entry in the Reports tab.</summary>
/// <remarks>
/// <para>Purpose: Electron's `messageReportBody`: the sender with its number flag and name, the broadcast in italics after the megaphone, one `To {name}: {text}` line for each message with the recipient's flag, and the strategy note, muted.</para>
/// <para>When to use: By <see cref="ReportsTab"/>, for an entry that holds a <see cref="SpeechReport"/>.</para>
/// <para>Expected outcome: Static functions with no state. Texts are plain text and wrap, and nothing is cut.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SpeechBody
{
    /// <summary>Builds the body of an entry.</summary>
    /// <remarks>
    /// <para>Purpose: The same marks as the message window, in the size of the other entries.</para>
    /// <para>When to use: By <see cref="ReportsTab"/>.</para>
    /// <para>Expected outcome: A column of controls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="speech">What the commander said.</param>
    /// <returns>The body.</returns>
    public static VBoxContainer Build(SpeechReport speech)
    {
        ArgumentNullException.ThrowIfNull(speech);
        var column = new VBoxContainer { Name = "SpeechBody", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 4);
        var sender = new HBoxContainer { Name = "Sender" };
        sender.AddThemeConstantOverride("separation", 5);
        sender.AddChild(Badge(speech.Sender.Number));
        var name = new Label { Text = speech.SenderName };
        name.AddThemeFontSizeOverride("font_size", 12);
        sender.AddChild(name);
        column.AddChild(sender);
        if (speech.Broadcast is { } broadcast)
        {
            var row = new HBoxContainer { Name = "Broadcast" };
            row.AddThemeConstantOverride("separation", 4);
            var icon = new Label { Text = MessageSections.BroadcastIcon, SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
            icon.AddThemeFontSizeOverride("font_size", 12);
            row.AddChild(icon);
            row.AddChild(SpeechText.Words(broadcast, speech.BroadcastOriginal ?? broadcast, true));
            column.AddChild(row);
        }

        foreach (SpeechLine line in speech.Lines)
        {
            var row = new HBoxContainer { Name = "To" + line.To.Number };
            row.AddThemeConstantOverride("separation", 4);
            if (!line.IsYou)
            {
                row.AddChild(Badge(line.To.Number));
            }

            row.AddChild(SpeechText.Words("To " + line.Label + ": " + line.Text, "To " + line.Label + ": " + line.Original, false));
            column.AddChild(row);
        }

        if (speech.Strategy is { } strategy)
        {
            column.AddChild(SpeechText.Words("Strategy: " + strategy, "Strategy: " + (speech.StrategyOriginal ?? strategy), false, true));
        }

        return column;
    }

    /// <summary>Makes a side's number flag.</summary>
    /// <remarks>
    /// <para>Purpose: The same badge as the top bar.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A badge that does not take the pointer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The side's number.</param>
    /// <returns>The badge.</returns>
    private static SeatBadge Badge(int number)
    {
        var badge = new SeatBadge { SizeFlagsVertical = Control.SizeFlags.ShrinkBegin, MouseFilter = Control.MouseFilterEnum.Ignore };
        badge.Show(number);
        return badge;
    }
}
