using System.Collections.Immutable;
using AgentWars.Presentation.Players;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The strip of banners at the top of the map.</summary>
/// <remarks>
/// <para>Purpose: Draws the <see cref="Banner"/> list of <see cref="MatchBanners"/>: a coloured dot, the title in bold with its sentence, and one button when the banner has an action. It decides nothing.</para>
/// <para>When to use: Add it to the match's chrome, give it the banners when they change and listen to <see cref="ActionPressed"/>.</para>
/// <para>Expected outcome: It takes no focus and lets every click that does not hit a button reach the map. A banner's text is drawn as plain text, never as markup, because it may hold a player's name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BannerStrip : VBoxContainer
{
    /// <summary>The banners drawn now, so an unchanged list is not drawn again.</summary>
    private ImmutableArray<Banner> _shown = [];

    /// <summary>Raised when a banner's button is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Leave match, Stop waiting and Watch are done by the owner.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the banner's action.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<BannerAction>? ActionPressed;

    /// <summary>Sets the name and the spacing.</summary>
    /// <remarks>
    /// <para>Purpose: Banners stack 8 px apart.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: An empty, click-through strip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BannerStrip()
    {
        Name = "BannerStrip";
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 8);
    }

    /// <summary>Whether any banner is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the owner skip the placing of an empty strip.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True while there is at least one banner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Any => !_shown.IsDefaultOrEmpty;

    /// <summary>Draws a list of banners.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the cards.</para>
    /// <para>When to use: When the list differs from the last one.</para>
    /// <para>Expected outcome: One card for each banner, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="banners">The banners.</param>
    public void Show(ImmutableArray<Banner> banners)
    {
        if (banners.SequenceEqual(_shown))
        {
            return;
        }

        _shown = banners;
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        foreach (Banner banner in banners)
        {
            AddChild(Card(banner));
        }
    }

    private PanelContainer Card(Banner banner)
    {
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), ContentMarginLeft = 14f, ContentMarginRight = 14f, ContentMarginTop = 10f, ContentMarginBottom = 10f };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        var card = new PanelContainer { Name = "Banner" + banner.Kind, MouseFilter = banner.Action == BannerAction.None ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop };
        card.AddThemeStyleboxOverride("panel", box);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(Dot(banner.Tone));
        var words = new RichTextLabel { FitContent = true, BbcodeEnabled = false, ScrollActive = false, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(200f, 0f) };
        words.AddThemeFontSizeOverride("normal_font_size", 14);
        words.AddThemeFontSizeOverride("bold_font_size", 14);
        words.PushBold();
        words.AddText(banner.Title);
        words.Pop();
        words.AddText(" " + banner.Text);
        row.AddChild(words);
        if (banner.ActionLabel is { } label)
        {
            BannerAction action = banner.Action;
            var button = new Button { Text = label, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0f, 34f), SizeFlagsVertical = SizeFlags.ShrinkCenter, Name = "Banner" + action };
            button.Pressed += () => ActionPressed?.Invoke(action);
            row.AddChild(button);
        }

        card.AddChild(row);
        return card;
    }

    private static ColorRect Dot(BannerTone tone)
    {
        var dot = new ColorRect { CustomMinimumSize = new Vector2(10f, 10f), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        dot.Color = tone switch
        {
            BannerTone.Alert => new Color("F28B8B"),
            BannerTone.Warning => ChromeTheme.ToColor(ChromeColors.Selection),
            _ => ChromeTheme.ToColor(ChromeColors.Accent),
        };
        return dot;
    }
}
