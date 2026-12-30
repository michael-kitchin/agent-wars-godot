using AgentWars.Core.Units;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;
using static AgentWars.Godot.Chrome.LobbyParts;

namespace AgentWars.Godot.Chrome;

/// <summary>Builds the Forces section and the Game Options button of the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: Game size, starting month and the caps and prices of the five unit types, as the reference lays them out, then the button that opens the popover.</para>
/// <para>When to use: When the screen renders its body.</para>
/// <para>Expected outcome: A section whose controls call back with the changed options.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LobbyForces
{
    /// <summary>The name of the button that opens the Game Options popover.</summary>
    public const string OptionsButtonName = "GameOptionsButton";

    /// <summary>Builds the section.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the title with the Advanced line, the two lists with the random month button, and the unit row.</para>
    /// <para>When to use: Each time the screen renders.</para>
    /// <para>Expected outcome: A box for the screen's scrolled body.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The screen's model.</param>
    /// <param name="change">Applies a change of the options.</param>
    /// <param name="openOptions">Opens or closes the popover, given the button.</param>
    /// <returns>The section.</returns>
    public static VBoxContainer Build(LobbyModel model, Action<LobbyOptions> change, Action<Button> openOptions)
    {
        LobbyOptions options = model.Options;
        ForcesSection forces = ForcesSection.Of(model.Map, options.ToMatchSettings());
        VBoxContainer box = Section("FORCES");
        if (forces.AdvancedLine.Length > 0)
        {
            Node title = box.GetChild(0);
            box.RemoveChild(title);
            var head = new HBoxContainer { Name = "ForcesHead" };
            head.AddChild(title);
            Label line = Muted(forces.AdvancedLine);
            line.AddThemeFontSizeOverride("font_size", 11);
            line.Name = "AdvancedTech";
            line.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            line.HorizontalAlignment = HorizontalAlignment.Right;
            head.AddChild(line);
            box.AddChild(head);
            box.MoveChild(head, 0);
        }

        var row = new HBoxContainer { Name = "SizeRow" };
        row.AddChild(new Label { Text = "Game size" });
        var size = new OptionPick<GameSize>(LobbyOptionTexts.Sizes, options.Size, LobbyOptionTexts.SizeLabel, value => change(options with { Size = value }));
        size.Button.SetTip(LobbyOptionTexts.SizeTip);
        size.Button.Name = "SizePick";
        row.AddChild(size.Button);
        row.AddChild(new Label { Text = "Starting month" });
        var month = new OptionPick<int>([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12], options.StartMonth, value => LobbyOptionTexts.Months[value - 1], value => change(options with { StartMonth = value }));
        month.Button.SetTip(LobbyOptionTexts.MonthTip);
        month.Button.Name = "MonthPick";

        // Godot's arrow and margins take more room than Chromium's, and an even split cut "September" short, so each pick is at
        // least as wide as its longest choice and the two share what is left.
        foreach (OptionButton pick in new[] { size.Button, month.Button })
        {
            pick.FitToLongestItem = true;
            pick.ClipText = false;
        }

        // Even so the row was 15 px wider than the panel, so the gaps and the room beside each arrow are narrower than the reference's.
        row.AddThemeConstantOverride("separation", 3);
        size.Button.AddThemeConstantOverride("arrow_margin", 2);
        month.Button.AddThemeConstantOverride("arrow_margin", 2);

        row.AddChild(month.Button);
        Button random = Action("↻", true, () => change(options with { StartMonth = System.Security.Cryptography.RandomNumberGenerator.GetInt32(12) + 1 }));
        random.CustomMinimumSize = new Vector2(30f, 30f);
        random.SetTip(LobbyOptionTexts.MonthRandomTip);
        random.Name = "RandomMonth";
        row.AddChild(random);
        box.AddChild(row);
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 12f) });
        box.AddChild(Units(forces));
        Button opener = Action("Game Options", true, () => { });
        opener.Name = OptionsButtonName;
        opener.CustomMinimumSize = new Vector2(0f, 28f);
        opener.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        opener.SetTip(LobbyOptionTexts.OptionsTip);
        opener.Pressed += () => openOptions(opener);
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 12f) });
        box.AddChild(opener);
        return box;
    }

    /// <summary>Builds the row of the five unit types.</summary>
    /// <remarks>
    /// <para>Purpose: Each type is the reference's gray coin with its dark glyph, the cap in bold, a dot and the price, spread over the row.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A row that fits the panel's width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="forces">The section's rows.</param>
    internal static HBoxContainer Units(ForcesSection forces)
    {
        var units = new HBoxContainer { Name = "Units", Alignment = BoxContainer.AlignmentMode.Center };
        units.AddThemeConstantOverride("separation", 4);
        foreach (ForcesRow row in forces.Rows)
        {
            var one = new HBoxContainer { Name = $"Unit{row.Type}", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            one.AddThemeConstantOverride("separation", 3);
            one.AddChild(Coin(row.Type));
            var cap = new Label { Text = row.Cap.ToString(System.Globalization.CultureInfo.InvariantCulture), Name = "Cap" };
            cap.AddThemeFontSizeOverride("font_size", 11);
            cap.AddThemeFontOverride("font", ChromeTheme.SemiBold);
            one.AddChild(cap);
            one.AddChild(Small("\u00b7"));
            one.AddChild(Small(row.Price is { } price ? BuildPopupTexts.Production(price) : "\u2014"));
            units.AddChild(one);
        }

        return units;
    }

    /// <summary>Builds the gray coin with a unit's glyph.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's 16 px token: a gray disc with a dark rim and a 12 px glyph.</para>
    /// <para>When to use: By <see cref="Units"/>.</para>
    /// <para>Expected outcome: A small round control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    private static PanelContainer Coin(UnitType type)
    {
        var disc = new StyleBoxFlat { BgColor = new Color("b0b0b0"), BorderColor = new Color("222222"), CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8, CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8 };
        disc.SetBorderWidthAll(1);
        var coin = new PanelContainer { CustomMinimumSize = new Vector2(16f, 16f), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        coin.AddThemeStyleboxOverride("panel", disc);
        coin.AddChild(new TextureRect
        {
            Texture = KeptResources.Load<Texture2D>($"res://Assets/Units/{UnitPictureNames.Of(type)}.svg"),
            CustomMinimumSize = new Vector2(12f, 12f),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Modulate = new Color(0.133f, 0.133f, 0.133f),
        });
        return coin;
    }

    /// <summary>Builds a small muted label.</summary>
    /// <remarks>
    /// <para>Purpose: The dot and the price are muted at 12 px.</para>
    /// <para>When to use: By <see cref="Units"/>.</para>
    /// <para>Expected outcome: A label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static Label Small(string text) => Muted(text);
}
