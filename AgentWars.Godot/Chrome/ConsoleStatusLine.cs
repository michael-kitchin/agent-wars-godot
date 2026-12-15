using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The line above Ready in the console's footer: a dot, a label, the model and the cost.</summary>
/// <remarks>
/// <para>Purpose: The reference's opponent status line, read-only and with no tip. The dot is grey while planning is off, teal while it is on and rose while a commander plans.</para>
/// <para>When to use: One in the footer, shown through <see cref="Show"/>.</para>
/// <para>Expected outcome: The label comes from <see cref="CommandersModel.FooterLabel"/>, the model's name is cut with an ellipsis when it is long, and the cost is the sum of the seats'.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ConsoleStatusLine : HBoxContainer
{
    /// <summary>The dot's colour while planning is off.</summary>
    private static readonly Color OffDot = ChromeTheme.ToColor(ChromeColors.DisabledGray);

    /// <summary>The dot's colour while planning is on.</summary>
    private static readonly Color OnDot = ChromeTheme.ToColor(ChromeColors.ButtonBorder);

    /// <summary>The dot's colour while a commander plans, the reference's rose edge.</summary>
    private static readonly Color PlanningDot = ChromeTheme.ToColor(RgbColor.FromHex("F0B4C8"));

    /// <summary>The dot.</summary>
    private readonly Panel _dot = new() { Name = "StatusDot", CustomMinimumSize = new Vector2(8f, 8f), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The dot's round face.</summary>
    private readonly StyleBoxFlat _face = new();

    /// <summary>The label, such as "Commanders ready".</summary>
    private readonly Label _label = new() { Name = "StatusLabel", MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The model's name, after a dot of its own.</summary>
    private readonly Label _model = new() { Name = "StatusModel", SizeFlagsHorizontal = SizeFlags.ExpandFill, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, ClipText = true, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The cost this match.</summary>
    private readonly Label _cost = new() { Name = "StatusCost", MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>Builds the line.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the four parts in the reference's order and type: 12 px, with the label and the cost in the text colour and the model muted.</para>
    /// <para>When to use: Once, when the node enters the tree.</para>
    /// <para>Expected outcome: The line is ready to show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 6);
        MouseFilter = MouseFilterEnum.Ignore;
        _face.SetCornerRadiusAll(4);
        _dot.AddThemeStyleboxOverride("panel", _face);
        foreach (Label label in new[] { _label, _model, _cost })
        {
            label.AddThemeFontSizeOverride("font_size", 12);
        }

        _label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.Text));
        _cost.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.Text));
        _model.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        AddChild(_dot);
        AddChild(_label);
        AddChild(_model);
        AddChild(_cost);
        Show(CommandersModel.Empty, 0, 0);
    }

    /// <summary>Shows the commanders' state.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the line in step with the model.</para>
    /// <para>When to use: After each view and each report.</para>
    /// <para>Expected outcome: The dot, label, model and cost follow the model. Setting the same text again costs nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">What the commanders are doing.</param>
    /// <param name="ready">How many seats that still play are ready.</param>
    /// <param name="active">How many seats still play.</param>
    public void Show(CommandersModel model, int ready, int active)
    {
        ArgumentNullException.ThrowIfNull(model);
        _face.BgColor = model.Dot switch
        {
            CommanderFooterDot.Planning => PlanningDot,
            CommanderFooterDot.On => OnDot,
            _ => OffDot,
        };
        _label.Text = model.FooterLabel(ready, active);
        _model.Text = "· " + model.ModelName;
        _cost.Text = CommanderCard.Dollars(model.TotalCost);
    }
}
