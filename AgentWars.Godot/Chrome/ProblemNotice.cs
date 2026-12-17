using AgentWars.Presentation.Diagnostics;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The small notice that shows once when something unexpected goes wrong.</summary>
/// <remarks>
/// <para>Purpose: Tells the player that something went wrong and that the log has the details, without stopping the game. It shows the first time an unexpected error happens in a run, and never again in that run.</para>
/// <para>When to use: <c>Main</c> adds one to its own layer, unless a picture or a measurement is being made.</para>
/// <para>Expected outcome: A panel at the top center below the top bar, with Open log folder and Close. It takes no focus, so keys still reach the map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ProblemNotice : PanelContainer
{
    /// <summary>The panel's width.</summary>
    private const float Width = 360f;

    /// <summary>The gap between the top bar and the panel.</summary>
    private const float Gap = 8f;

    /// <summary>The count of unexpected errors, which hands out the notice once.</summary>
    /// <remarks>
    /// <para>Purpose: The notice shows when it says so.</para>
    /// <para>When to use: Set before the notice enters the tree.</para>
    /// <para>Expected outcome: Required.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnexpectedErrors Errors { get; init; }

    /// <summary>Builds the panel, hidden.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the chrome theme on itself, because it sits in a layer outside the interface root, and lays out the words and the two buttons.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A hidden panel in the style of the dialogs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        Theme = ChromeTheme.Build();
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop;
        AnchorLeft = 0.5f;
        AnchorRight = 0.5f;
        OffsetLeft = -Width / 2f;
        OffsetRight = Width / 2f;
        OffsetTop = TopBar.BarHeight + Gap;
        var frame = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginLeft = 12f, ContentMarginRight = 12f, ContentMarginTop = 10f, ContentMarginBottom = 10f };
        frame.SetBorderWidthAll(1);
        frame.SetCornerRadiusAll(4);
        AddThemeStyleboxOverride("panel", frame);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        var words = new Label { Text = FailureTexts.Unexpected, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
        words.AddThemeFontSizeOverride("font_size", 14);
        box.AddChild(words);
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        buttons.AddThemeConstantOverride("separation", 8);
        Button open = NoticeButton(FailureTexts.OpenLogFolder);
        open.Pressed += LogFolder.Open;
        Button close = NoticeButton("Close");
        close.Pressed += () => Visible = false;
        buttons.AddChild(open);
        buttons.AddChild(close);
        box.AddChild(buttons);
        AddChild(box);
    }

    /// <summary>Shows the notice when the first unexpected error has been reported.</summary>
    /// <remarks>
    /// <para>Purpose: The engine reports errors from any thread, so the panel looks on the main thread.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The panel shows once. Once it is closed it stays closed, because the count never hands out the notice again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">Not used.</param>
    public override void _Process(double delta)
    {
        if (!Visible && Errors.TakeNotice())
        {
            Visible = true;
        }
    }

    /// <summary>Makes a button that takes no focus.</summary>
    /// <remarks>
    /// <para>Purpose: Keys still reach the map while the notice shows.</para>
    /// <para>When to use: For each of the two buttons.</para>
    /// <para>Expected outcome: A button with the given caption.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The caption.</param>
    /// <returns>The button.</returns>
    private static Button NoticeButton(string text) => new() { Text = text, FocusMode = FocusModeEnum.None };
}
