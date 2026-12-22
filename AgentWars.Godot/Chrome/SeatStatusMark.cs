using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The mark of a seat's status in the top bar.</summary>
/// <remarks>
/// <para>Purpose: Draws the reference's marks: an arc for planning, and a green check for ready.</para>
/// <para>When to use: Add one to a chip, with its status and the seat's text color.</para>
/// <para>Expected outcome: A 14 pixel square with the mark.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class SeatStatusMark : Control
{
    /// <summary>The check color of a seat that is ready.</summary>
    private static readonly Color ReadyGreen = ChromeTheme.ToColor(ChromeColors.ReadyMark);

    /// <summary>The status to draw.</summary>
    public SeatStatusKind Status { get; init; }

    /// <summary>The color of the planning arc.</summary>
    public Color Tint { get; init; } = Colors.White;

    /// <summary>Sets the size.</summary>
    /// <remarks>
    /// <para>Purpose: Reserves room for the mark.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A 14 pixel square that centers in the bar.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(14f, 14f);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Draws the mark.</summary>
    /// <remarks>
    /// <para>Purpose: An arc for planning, a check for ready.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The mark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        if (Status == SeatStatusKind.Ready)
        {
            DrawPolyline([new Vector2(2f, 7.5f), new Vector2(5.5f, 11f), new Vector2(12f, 3.5f)], ReadyGreen, 2f, true);
        }
        else if (Status == SeatStatusKind.Away)
        {
            // A ring with a slash: the person's connection is gone.
            Color alert = ChromeTheme.ToColor(ChromeColors.ErrorText);
            DrawArc(new Vector2(7f, 7f), 5f, 0f, Mathf.Tau, 20, alert, 1.5f, true);
            DrawLine(new Vector2(3.5f, 10.5f), new Vector2(10.5f, 3.5f), alert, 1.5f, true);
        }
        else if (Status == SeatStatusKind.StandIn)
        {
            // A small diamond: the stand-in commander plays.
            Color gold = ChromeTheme.ToColor(ChromeColors.Selection);
            DrawColoredPolygon([new Vector2(7f, 1.5f), new Vector2(12.5f, 7f), new Vector2(7f, 12.5f), new Vector2(1.5f, 7f)], gold);
        }
        else if (Status == SeatStatusKind.Vacant)
        {
            // A dotted ring: nobody sits here.
            Color muted = ChromeTheme.ToColor(ChromeColors.MutedText);
            for (int dot = 0; dot < 8; dot++)
            {
                float angle = dot * Mathf.Tau / 8f;
                DrawCircle(new Vector2(7f + (5f * Mathf.Cos(angle)), 7f + (5f * Mathf.Sin(angle))), 1f, muted);
            }
        }
        else
        {
            DrawArc(new Vector2(7f, 7f), 5f, -Mathf.Pi / 2f, Mathf.Pi, 16, Tint, 2f, true);
        }
    }
}
