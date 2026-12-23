using System.Collections.Immutable;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Writes a tip's runs into a rich text label.</summary>
/// <remarks>
/// <para>Purpose: The tooltip panel and the Tactical Battles list show the same hex tip, so one writer draws the flags, icons, bold and muted runs, and short section gaps for both.</para>
/// <para>When to use: When a label must show a <see cref="TipText"/>.</para>
/// <para>Expected outcome: The label holds the tip line by line. Bold text uses the label's own bold font override.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TipTextWriter
{
    /// <summary>The size of the blank line that a section gap draws, so the gap is short.</summary>
    private const int GapFontSize = 4;

    /// <summary>Writes a tip's lines into a label.</summary>
    /// <remarks>
    /// <para>Purpose: Draws a section gap as a short blank line, and breaks lines between the others.</para>
    /// <para>When to use: When the label's tip changed.</para>
    /// <para>Expected outcome: The label holds the tip's runs line by line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label, which is cleared first.</param>
    /// <param name="tip">The tip.</param>
    /// <param name="flags">The flag atlas for the flag chips, or null when there is none.</param>
    public static void Fill(RichTextLabel label, TipText tip, FlagAtlas? flags)
    {
        label.Clear();
        bool afterGap = true;
        foreach (ImmutableArray<TipRun> line in tip.Lines)
        {
            bool gap = line.Length == 1 && line[0].Style == TipRunStyle.SectionGap;
            if (gap)
            {
                label.AddText("\n");
                label.PushFontSize(GapFontSize);
                label.AddText(" \n");
                label.Pop();
                afterGap = true;
                continue;
            }

            if (!afterGap)
            {
                label.AddText("\n");
            }

            afterGap = false;
            foreach (TipRun run in line)
            {
                AddRun(label, run, flags);
            }
        }
    }

    /// <summary>Writes one run with its flag or icon and style.</summary>
    /// <remarks>
    /// <para>Purpose: Puts a flag or icon chip before the text, and draws bold and muted runs in their style.</para>
    /// <para>When to use: By <see cref="Fill"/> for each run.</para>
    /// <para>Expected outcome: The run's pictures and text are added to the label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static void AddRun(RichTextLabel label, TipRun run, FlagAtlas? flags)
    {
        if (run.Seat is { } seat)
        {
            label.AddImage(SeatFlagPicture.Of(seat), SeatFlagPicture.DrawnWidth, SeatFlagPicture.DrawnHeight, null, InlineAlignment.Center);
            label.AddText(" ");
        }

        if (run.FlagCode is not null && flags is { } atlas)
        {
            label.AddImage(TipPictures.Flag(atlas, run.FlagCode), TipPictures.ChipWidth, TipPictures.ChipHeight, null, InlineAlignment.Center);
            label.AddText(" ");
        }

        if (TipPictures.Of(run.Icon) is { } icon)
        {
            bool chip = TipIcons.IsSwatch(run.Icon);
            label.AddImage(icon, chip ? TipPictures.ChipWidth : TipPictures.IconSize, chip ? TipPictures.ChipHeight : TipPictures.IconSize, null, InlineAlignment.Center);
            label.AddText(" ");
        }

        switch (run.Style)
        {
            case TipRunStyle.Bold:
                label.PushBold();
                label.AddText(run.Text);
                label.Pop();
                break;
            case TipRunStyle.Muted:
                label.PushColor(ChromeTheme.ToColor(ChromeColors.MutedText));
                label.AddText(run.Text);
                label.Pop();
                break;
            default:
                label.AddText(run.Text);
                break;
        }
    }
}
