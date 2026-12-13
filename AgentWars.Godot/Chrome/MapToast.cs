using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The message that appears over the map.</summary>
/// <remarks>
/// <para>Purpose: Shows an error, such as a refused request, for 24 seconds as the reference does, in the error color. A newer message replaces the older one.</para>
/// <para>When to use: Add it to the interface, and call <see cref="Show"/>.</para>
/// <para>Expected outcome: A panel under the top bar that hides itself.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MapToast : PanelContainer
{
    /// <summary>How long a toast stays, in seconds.</summary>
    private const double LifetimeSeconds = 24.0;

    /// <summary>The text.</summary>
    private readonly Label _text = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(360f, 0f) };

    /// <summary>Seconds left.</summary>
    private double _left;

    /// <summary>Adds the label and hides the panel.</summary>
    /// <remarks>
    /// <para>Purpose: The toast is invisible until a message arrives.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A hidden panel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        _text.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.ErrorText));
        AddChild(_text);
        Visible = false;
    }

    /// <summary>Shows a message.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces any message and restarts the timer.</para>
    /// <para>When to use: When a request is refused or an action is not allowed.</para>
    /// <para>Expected outcome: The panel shows the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The sentence.</param>
    public void Show(string message)
    {
        _text.Text = message;
        _left = LifetimeSeconds;
        Visible = true;
    }

    /// <summary>Hides the toast when its time is up.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the lifetime down.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The panel hides after 24 seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (Visible && (_left -= delta) <= 0.0)
        {
            Visible = false;
        }
    }
}
