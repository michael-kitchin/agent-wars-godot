using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Reports;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Draws a report as text with flags and type icons.</summary>
/// <remarks>
/// <para>Purpose: The toast and the Reports tab show the same <see cref="ReportText"/>. A unit that was lost is drawn with its origin flag, a group with its type's icon, and a section by its bold title, as the reference draws them.</para>
/// <para>When to use: In the map toast and in each entry of the Reports tab.</para>
/// <para>Expected outcome: A wrapped block that is as high as its text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ReportBody : RichTextLabel
{
    /// <summary>The height of a flag or an icon in the text.</summary>
    private const int PictureHeight = 12;

    /// <summary>The picture that holds every flag.</summary>
    private static Texture2D? _flagSheet;

    /// <summary>Sets up the block.</summary>
    /// <remarks>
    /// <para>Purpose: The block wraps and is as high as its text, with no scroll of its own.</para>
    /// <para>When to use: When the block is made.</para>
    /// <para>Expected outcome: A fitted label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReportBody()
    {
        FitContent = true;
        ScrollActive = false;
        BbcodeEnabled = false;
        AutowrapMode = TextServer.AutowrapMode.WordSmart;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeColorOverride("default_color", ChromeTheme.ToColor(ChromeColors.Text));
        AddThemeFontSizeOverride("normal_font_size", 12);
        AddThemeFontSizeOverride("bold_font_size", 12);
        AddThemeFontOverride("bold_font", ChromeTheme.Bold);
        AddThemeConstantOverride("line_separation", 3);
    }

    /// <summary>Shows a plain sentence.</summary>
    /// <remarks>
    /// <para>Purpose: An error toast is one sentence.</para>
    /// <para>When to use: For a refusal.</para>
    /// <para>Expected outcome: The text, with no sections.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The sentence.</param>
    public void ShowPlain(string text)
    {
        Clear();
        AddText(text);
    }

    /// <summary>Shows a report.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the sections, their lines, and the flags and icons of the runs. A toast draws them as the reference's <c>appendMapToastMessageBody</c> does: a bold title that ends with a colon, a blank line before every section but the first, and each line as a bullet, indented under a title.</para>
    /// <para>When to use: When a toast or an entry is made.</para>
    /// <para>Expected outcome: A bold title for each titled section, then its lines, in the toast's layout when <paramref name="bulleted"/> is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="report">The report.</param>
    /// <param name="atlas">The flag atlas of the map.</param>
    /// <param name="bulleted">Whether to draw the toast's layout of colons, gaps and bullets.</param>
    public void ShowReport(ReportText report, FlagAtlas atlas, bool bulleted = false)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(atlas);
        Clear();
        bool first = true;
        foreach (ReportSection section in report.Sections)
        {
            if (!first)
            {
                Newline();
                if (bulleted)
                {
                    Newline();
                }
            }

            first = false;
            bool lead = true;
            bool titled = section.Title.Length > 0;
            if (titled)
            {
                if (section.FlagSeat is { } owner)
                {
                    AddImage(SeatFlagPicture.Of(owner), SeatFlagPicture.DrawnWidth, SeatFlagPicture.DrawnHeight);
                    AddText(" ");
                }

                PushBold();
                AddText(bulleted ? section.ToastTitle : section.Title);
                Pop();
                lead = false;
            }

            foreach (ReportLine line in section.Lines)
            {
                if (!lead)
                {
                    Newline();
                }

                lead = false;
                if (bulleted && titled)
                {
                    PushIndent(1);
                }

                if (bulleted)
                {
                    AddText("\u2022 ");
                }

                foreach (ReportRun run in line.Runs)
                {
                    AddRun(run, atlas);
                }

                if (bulleted && titled)
                {
                    Pop();
                }
            }
        }
    }

    /// <summary>Draws one run.</summary>
    /// <remarks>
    /// <para>Purpose: A unit gets its flag before the name, and a group its type's icon.</para>
    /// <para>When to use: By <see cref="ShowReport"/>.</para>
    /// <para>Expected outcome: The run is added.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="run">The run.</param>
    /// <param name="atlas">The flag atlas.</param>
    private void AddRun(ReportRun run, FlagAtlas atlas)
    {
        switch (run.Kind)
        {
            case ReportRunKind.Unit when run.OriginCode is not null:
                _flagSheet ??= GD.Load<Texture2D>("res://Assets/Flags/flags.png");
                FlagBox box = atlas.BoxOf(run.OriginCode);
                AddImage(new AtlasTexture { Atlas = _flagSheet, Region = new Rect2(box.X, box.Y, box.Width, box.Height) }, 15, 10);
                AddText(" ");
                AddText(run.Text);
                break;
            case ReportRunKind.Side when run.Seat is { } seat:
                AddImage(SeatFlagPicture.Of(seat), SeatFlagPicture.DrawnWidth, SeatFlagPicture.DrawnHeight);
                AddText(" ");
                AddText(run.Text);
                break;
            case ReportRunKind.Group when run.Type is { } type:
                AddImage(GD.Load<Texture2D>($"res://Assets/Units/{UnitCoinKit.NameOf(type)}.svg"), PictureHeight, PictureHeight);
                AddText(" ");
                AddText(run.Text);
                break;
            default:
                AddText(run.Text);
                break;
        }
    }
}
