using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using AgentWars.Godot.Chrome;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>The top bar's contents while a battle is on screen.</summary>
/// <remarks>
/// <para>Purpose: Names the battle and its beat, shows the force bar and holds Exit Battle, in place of the match status, as the reference's battle header does. The sizes are those of the reference's style sheet.</para>
/// <para>When to use: One for each match. <see cref="BattleWiring"/> gives it to the top bar when a battle opens and takes it back when the battle closes.</para>
/// <para>Expected outcome: Follows <see cref="BattleHeaderModel"/> after each <see cref="Show"/>, and raises <see cref="ExitPressed"/> once for each press of an enabled button.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BattleHeader : HBoxContainer
{
    /// <summary>The widest that the place block grows.</summary>
    private const float PlaceWidth = 430f;

    /// <summary>The title.</summary>
    private readonly Label _title = new();

    /// <summary>The hex's place name.</summary>
    private readonly Label _caption = Muted(clip: true);

    /// <summary>The part of the status before the countdown.</summary>
    private readonly Label _before = Muted();

    /// <summary>The countdown.</summary>
    private readonly Label _left = Muted();

    /// <summary>The rest of the status.</summary>
    private readonly Label _after = Muted(clip: true);

    /// <summary>The place block.</summary>
    private readonly VBoxContainer _place = new();

    /// <summary>The force bar.</summary>
    private readonly BattleForceBar _force = new();

    /// <summary>The block that holds Exit Battle.</summary>
    private readonly PanelContainer _exitBlock = Divided(12);

    /// <summary>The Exit Battle button.</summary>
    private readonly Button _exit = new() { Text = "Exit Battle", Name = "ExitBattle", Icon = ChromeIcons.Exit, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0f, 30f) };

    /// <summary>Raised when an enabled Exit Battle is pressed.</summary>
    public event Action? ExitPressed;

    /// <summary>Makes the header's three blocks.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the place block, the centered force bar and the exit block once.</para>
    /// <para>When to use: By <see cref="BattleWiring"/>.</para>
    /// <para>Expected outcome: An empty header.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleHeader()
    {
        Name = "BattleHeader";
        AddThemeConstantOverride("separation", 0);
        _title.AddThemeFontSizeOverride("font_size", 14);
        _title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        _place.AddThemeConstantOverride("separation", 4);
        _place.Alignment = BoxContainer.AlignmentMode.Center;
        var titleLine = new HBoxContainer();
        titleLine.AddThemeConstantOverride("separation", 6);
        _caption.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        titleLine.AddChild(_title);
        titleLine.AddChild(_caption);
        var status = new HBoxContainer();
        status.AddThemeConstantOverride("separation", 0);
        _after.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        status.AddChild(_before);
        status.AddChild(_left);
        status.AddChild(_after);
        _place.AddChild(titleLine);
        _place.AddChild(status);
        var placeMargin = new MarginContainer();
        placeMargin.AddThemeConstantOverride("margin_left", 14);
        placeMargin.AddThemeConstantOverride("margin_right", 14);
        placeMargin.AddChild(_place);
        AddChild(placeMargin);
        PanelContainer center = Divided(12);
        center.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var centered = new CenterContainer();
        centered.AddChild(_force);
        center.AddChild(centered);
        AddChild(center);
        _exit.AddThemeFontSizeOverride("font_size", 12);
        foreach (string state in new[] { "normal", "focus", "pressed", "disabled" })
        {
            _exit.AddThemeStyleboxOverride(state, ChromeTheme.PaddedButtonBox(ChromeColors.ButtonFace, 12, 0));
        }

        _exit.AddThemeStyleboxOverride("hover", ChromeTheme.PaddedButtonBox(ChromeColors.ButtonHover, 12, 0));
        _exit.SetTip(ControlTipKind.ExitBattle);
        _exit.Pressed += () => ExitPressed?.Invoke();
        _exitBlock.AddChild(_exit);
        AddChild(_exitBlock);
    }

    /// <summary>Shows a model.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the title, the caption, the status with its countdown and the force bar, and sizes the place block to its text, up to 430 px.</para>
    /// <para>When to use: Whenever the model changes.</para>
    /// <para>Expected outcome: The header follows the model. The countdown is crimson when it is urgent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The header's model.</param>
    public void Show(BattleHeaderModel model)
    {
        _title.Text = model.Title;
        _caption.Text = model.Caption;
        _before.Text = model.BeforeBeatsLeft;
        _left.Text = model.BeatsLeft ?? string.Empty;
        _left.AddThemeColorOverride("font_color", ChromeTheme.ToColor(model.BeatsLeftUrgent ? ChromeColors.Attack : ChromeColors.MutedText));
        _after.Text = model.AfterBeatsLeft;
        float natural = Math.Max(_title.GetMinimumSize().X + 6f + CaptionWidth(), _before.GetMinimumSize().X + _left.GetMinimumSize().X + AfterWidth());
        _place.CustomMinimumSize = new Vector2(Math.Min(PlaceWidth - 28f, natural), 0f);
        _force.Show(model);
    }

    /// <summary>Sets how Exit Battle shows.</summary>
    /// <remarks>
    /// <para>Purpose: The button is hidden while a result shows and disabled while the battle opens, plays or closes.</para>
    /// <para>When to use: Whenever the battle's stage changes.</para>
    /// <para>Expected outcome: The button, with its divider, shows or hides, and enables or disables.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="visible">Whether the button shows.</param>
    /// <param name="enabled">Whether a press counts.</param>
    public void SetExit(bool visible, bool enabled)
    {
        _exitBlock.Visible = visible;
        _exit.Disabled = !enabled;
    }

    /// <summary>The width of the caption's text.</summary>
    private float CaptionWidth() => _caption.Text.Length == 0 ? 0f : _caption.GetThemeFont("font").GetStringSize(_caption.Text, HorizontalAlignment.Left, -1f, 12).X;

    /// <summary>The width of the status text after the countdown.</summary>
    private float AfterWidth() => _after.GetThemeFont("font").GetStringSize(_after.Text, HorizontalAlignment.Left, -1f, 12).X;

    /// <summary>Makes a muted label of the status line.</summary>
    /// <param name="clip">Whether the label gives way with an ellipsis.</param>
    private static Label Muted(bool clip = false)
    {
        var label = new Label();
        if (clip)
        {
            label.ClipText = true;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        }

        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        return label;
    }

    /// <summary>Makes a block with a divider on its left.</summary>
    /// <param name="padding">The padding on both sides.</param>
    private static PanelContainer Divided(int padding)
    {
        var block = new PanelContainer();
        var box = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderWidthLeft = 1, ContentMarginLeft = padding, ContentMarginRight = padding };
        block.AddThemeStyleboxOverride("panel", box);
        return block;
    }

    /// <summary>Chooses the Exit button's tip for the kind of battle.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that the player fights brings back the world-map orders, and the tip says so.</para>
    /// <para>When to use: Each time the header is shown.</para>
    /// <para>Expected outcome: The tip of the party's or the observer's button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="party">Whether the client is a party of the battle.</param>
    public void SetParty(bool party) => _exit.SetTip(party ? ControlTipKind.HumanExitBattle : ControlTipKind.ExitBattle);

    /// <summary>Disables the Exit button and keeps its visibility.</summary>
    /// <remarks>
    /// <para>Purpose: After a press of Ready and until the next beat or a refusal, Exit does nothing, as in the reference.</para>
    /// <para>When to use: Right after <see cref="SetExit"/> while that holds.</para>
    /// <para>Expected outcome: The button stays as it is shown, but disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void DisableExit() => _exit.Disabled = true;
}
