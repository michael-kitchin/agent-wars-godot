using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The dialog that tells a seat that it is out of the match.</summary>
/// <remarks>
/// <para>Purpose: Opens after the turn's playback with who knocked the seat out and its place. Watch the rest observes every side, and Leave ends the match.</para>
/// <para>When to use: The match chrome owns one and opens it with <see cref="Show"/>.</para>
/// <para>Expected outcome: Closes only by one of its two buttons.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class KnockedOutDialog : ModalDialog
{
    /// <summary>The lead sentence.</summary>
    private readonly Label _lead = new() { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };

    /// <summary>The place sentence.</summary>
    private readonly Label _place = new() { HorizontalAlignment = HorizontalAlignment.Center };

    /// <summary>The title.</summary>
    private readonly Label _title = new() { HorizontalAlignment = HorizontalAlignment.Center };

    /// <summary>Raised by Watch the rest.</summary>
    /// <remarks>
    /// <para>Purpose: The client observes every side with the next turn on automatic.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised after the dialog closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? WatchRequested;

    /// <summary>Raised by Leave.</summary>
    /// <remarks>
    /// <para>Purpose: The client ends the match and returns to the new-game screen.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised after the dialog closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? LeaveRequested;

    /// <summary>Builds the labels and the two buttons.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the content up once.</para>
    /// <para>When to use: By the game.</para>
    /// <para>Expected outcome: A hidden dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public KnockedOutDialog()
    {
        Body.AddChild(_title);
        Body.AddChild(_lead);
        Body.AddChild(_place);
        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 12);
        var watch = new Button { Text = "Watch the rest", Name = "Watch", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        watch.Pressed += () =>
        {
            Close();
            WatchRequested?.Invoke();
        };
        var leave = new Button { Text = "Leave", Name = "Leave", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        leave.Pressed += () =>
        {
            Close();
            LeaveRequested?.Invoke();
        };
        buttons.AddChild(watch);
        buttons.AddChild(leave);
        Body.AddChild(buttons);
    }

    /// <summary>Opens the dialog with its words.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the title, the lead and the place.</para>
    /// <para>When to use: When the end of a turn calls for it.</para>
    /// <para>Expected outcome: The dialog is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The words.</param>
    public void Show(KnockedOutText text)
    {
        _title.Text = text.Title;
        _lead.Text = text.Lead;
        _place.Text = text.PlaceLine;
        Open();
    }
}
