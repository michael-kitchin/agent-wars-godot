using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Builds the line that names the place and the chips of the selection panel.</summary>
/// <remarks>
/// <para>Purpose: The top of the expanded details: the hex's caption with its country flags, then the chips for terrain, weather, tech tier, production and home, each with its picture, in the reference's chip style.</para>
/// <para>When to use: By <see cref="SelectionDetails"/> each time a model is shown.</para>
/// <para>Expected outcome: The container gets the caption and the chips at its start.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SelectionHeader
{
    /// <summary>The reference's chip text size.</summary>
    private const int ChipFontSize = 12;

    /// <summary>The border of an opponent's home chip.</summary>
    private static readonly RgbColor OpponentEdge = RgbColor.FromHex("F0B4C8");

    /// <summary>Adds the caption and the chips.</summary>
    /// <remarks>
    /// <para>Purpose: Names the place first, because the reference does.</para>
    /// <para>When to use: At the start of the details.</para>
    /// <para>Expected outcome: Up to two children are added.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The container.</param>
    /// <param name="model">The model.</param>
    /// <param name="flags">The flag maker, for the caption's flags.</param>
    public static void Fill(VBoxContainer body, SelectionPanelModel model, UnitFlags flags)
    {
        if (!model.Place.IsDefaultOrEmpty)
        {
            RichTextLabel caption = RunsLabel(model.Place, flags, 12);
            caption.Name = "Place";
            caption.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            body.AddChild(caption);
        }

        var chips = new HFlowContainer { Name = "Chips" };
        chips.AddThemeConstantOverride("h_separation", 6);
        chips.AddThemeConstantOverride("v_separation", 4);
        foreach (PanelChip chip in model.Chips)
        {
            chips.AddChild(ChipOf(chip));
        }

        body.AddChild(chips);
    }

    /// <summary>Builds one chip.</summary>
    /// <remarks>
    /// <para>Purpose: A rounded label, with a picture before its words where it has one. Home has the teal edge and an opponent's home the pink one.</para>
    /// <para>When to use: By <see cref="Fill"/>.</para>
    /// <para>Expected outcome: A chip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chip">The chip.</param>
    private static PanelContainer ChipOf(PanelChip chip)
    {
        RgbColor edge = chip.Kind switch
        {
            "home" => ChromeColors.Accent,
            "enemy-home" => OpponentEdge,
            _ => ChromeColors.Border,
        };
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Raised), BorderColor = ChromeTheme.ToColor(edge), ContentMarginLeft = 8f, ContentMarginRight = 8f, ContentMarginTop = 2f, ContentMarginBottom = 2f };
        box.SetCornerRadiusAll(10);
        box.SetBorderWidthAll(1);
        var panel = new PanelContainer { Name = chip.Kind, MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", box);
        var line = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 4);
        if (TipPictures.Of(chip.Icon) is { } picture)
        {
            bool swatch = TipIcons.IsSwatch(chip.Icon);
            line.AddChild(new TextureRect
            {
                Texture = picture,
                CustomMinimumSize = swatch ? new Vector2(TipPictures.ChipWidth, TipPictures.ChipHeight) : new Vector2(TipPictures.IconSize, TipPictures.IconSize),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }

        var label = new Label { Text = chip.Text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", ChipFontSize);
        line.AddChild(label);
        panel.AddChild(line);
        return panel;
    }

    /// <summary>Builds a label from runs of text, flags and pictures.</summary>
    /// <remarks>
    /// <para>Purpose: The caption mixes bold headings, country flags and plain words in one flow.</para>
    /// <para>When to use: By <see cref="Fill"/>.</para>
    /// <para>Expected outcome: A label that is as tall as its text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="runs">The runs.</param>
    /// <param name="flags">The flag maker.</param>
    /// <param name="size">The text size.</param>
    private static RichTextLabel RunsLabel(IEnumerable<TipRun> runs, UnitFlags flags, int size)
    {
        var label = new RichTextLabel { FitContent = true, BbcodeEnabled = false, ScrollActive = false, MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        label.AddThemeFontSizeOverride("normal_font_size", size);
        label.AddThemeFontSizeOverride("bold_font_size", size);
        label.AddThemeColorOverride("default_color", ChromeTheme.ToColor(ChromeColors.Text));
        foreach (TipRun run in runs)
        {
            if (run.FlagCode is not null)
            {
                label.AddImage(TipPictures.Flag(flags.Atlas, run.FlagCode), TipPictures.ChipWidth, TipPictures.ChipHeight, null, InlineAlignment.Center);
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
}
