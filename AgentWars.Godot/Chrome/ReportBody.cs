using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Messages;
using AgentWars.Presentation.Reports;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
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
        AddThemeFontSizeOverride("normal_font_size", MessageTypeLook.LineFontSize);
        AddThemeFontSizeOverride("bold_font_size", MessageTypeLook.LineFontSize);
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
    /// <para>Expected outcome: A bold title for each titled section, then its lines, in the plain layout of the Reports tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="report">The report.</param>
    /// <param name="atlas">The flag atlas of the map.</param>
    public void ShowReport(ReportText report, FlagAtlas atlas)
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
            }

            first = false;
            bool lead = true;
            if (section.Title.Length > 0)
            {
                AddFlag(section);
                PushBold();
                AddText(section.Title);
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
                foreach (ReportRun run in line.Runs)
                {
                    AddRun(run, atlas);
                }
            }
        }
    }

    /// <summary>Shows one section as the turn toast does.</summary>
    /// <remarks>
    /// <para>Purpose: A title with its flag and a colon, then each line as a bullet, indented under the title, in the type of the message window. The space between sections is the toast's.</para>
    /// <para>When to use: By <see cref="MapToast"/>, one body for each section.</para>
    /// <para>Expected outcome: The section alone. A section with no title has its bullets at the edge.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when an argument is null.</para>
    /// </remarks>
    /// <param name="section">The section.</param>
    /// <param name="atlas">The flags.</param>
    public void ShowToastSection(ReportSection section, FlagAtlas atlas)
    {
        ArgumentNullException.ThrowIfNull(section);
        ArgumentNullException.ThrowIfNull(atlas);
        Clear();
        bool titled = section.Title.Length > 0;
        if (titled)
        {
            AddFlag(section);
            PushBold();
            PushFontSize(MessageTypeLook.TitleFontSize);
            AddText(section.ToastTitle);
            Pop();
            Pop();
        }

        bool lead = !titled;
        foreach (ReportLine line in section.Lines)
        {
            if (!lead)
            {
                Newline();
            }

            lead = false;
            if (titled)
            {
                PushIndent(1);
            }

            AddText("\u2022 ");
            foreach (ReportRun run in line.Runs)
            {
                AddRun(run, atlas);
            }

            if (titled)
            {
                Pop();
            }
        }
    }

    /// <summary>Puts a section's flag before its title, when it has one.</summary>
    private void AddFlag(ReportSection section)
    {
        if (section.FlagSeat is { } owner)
        {
            this.PutImage(SeatFlagPicture.Of(owner), SeatFlagPicture.DrawnWidth, SeatFlagPicture.DrawnHeight);
            AddText(" ");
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
                _flagSheet ??= KeptResources.Load<Texture2D>("res://Assets/Flags/flags.png");
                FlagBox box = atlas.BoxOf(run.OriginCode);
                this.PutImage(new AtlasTexture { Atlas = _flagSheet, Region = new Rect2(box.X, box.Y, box.Width, box.Height) }, 15, 10);
                AddText(" ");
                AddText(run.Text);
                break;
            case ReportRunKind.Side when run.Seat is { } seat:
                this.PutImage(SeatFlagPicture.Of(seat), SeatFlagPicture.DrawnWidth, SeatFlagPicture.DrawnHeight);
                AddText(" ");
                AddText(run.Text);
                break;
            case ReportRunKind.Group when run.Type is { } type:
                this.PutImage(KeptResources.Load<Texture2D>($"res://Assets/Units/{UnitPictureNames.Of(type)}.svg"), PictureHeight, PictureHeight);
                AddText(" ");
                AddText(run.Text);
                break;
            default:
                AddText(run.Text);
                break;
        }
    }
}
