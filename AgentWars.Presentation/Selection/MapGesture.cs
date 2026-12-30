namespace AgentWars.Presentation.Selection;

/// <summary>Decides what clicks and presses on the map mean.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>mapPlanningGesture.ts</c> and <c>soleSelectableHumanUnit.ts</c>, so the rules sit in a tested class and the Godot input only reports presses.</para>
/// <para>When to use: On every left press and click of the map.</para>
/// <para>Expected outcome: Plain decisions. The class holds no clock and no timer: the caller passes the time and runs the delays.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapGesture
{
    /// <summary>How long after a press that a double-click keeps the selection of the first press, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: The selection that a double-click uses is the one from the start of the gesture.</para>
    /// <para>When to use: By <see cref="Press"/>.</para>
    /// <para>Expected outcome: 500.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int FreezeMs = 500;

    /// <summary>How far the second press may be from the first, in pixels, on each axis.</summary>
    /// <remarks>
    /// <para>Purpose: A second press elsewhere is a new gesture.</para>
    /// <para>When to use: By <see cref="Press"/> and when a press away closes a scheduled callout.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double AnchorTolerancePx = 6;

    /// <summary>The delay before a single click selects a unit or opens the callout, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a double-click time to arrive first.</para>
    /// <para>When to use: By the map input's timer.</para>
    /// <para>Expected outcome: 250.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int SingleSelectDelayMs = 250;

    /// <summary>Decides what a press does to the gesture's snapshot of the selection.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>resolveMapGesturePress</c>. A press that continues a gesture, within 500 ms and 6 pixels of the snapshot with no Shift, keeps the snapshot, restores its selection if the live one changed, and blocks retargeting to the coin under it.</para>
    /// <para>When to use: On each left press, before anything else.</para>
    /// <para>Expected outcome: Refresh the snapshot, or keep it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="press">The press.</param>
    public static GestureDecision Press(GesturePress press)
    {
        bool withinWindow = press.SnapshotAtMs != 0 && press.NowMs - press.SnapshotAtMs <= FreezeMs;
        bool withinAnchor = Math.Abs(press.X - press.SnapshotX) <= AnchorTolerancePx && Math.Abs(press.Y - press.SnapshotY) <= AnchorTolerancePx;
        bool continues = withinWindow && withinAnchor && !press.Shift && press.SnapshotUnitCount > 0;
        return continues ? new GestureDecision(false, press.LiveSelectionDiffers, true) : new GestureDecision(true, false, false);
    }

    /// <summary>Decides what a left click does.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the click rules of the selection model: nothing while an aim is on, a hex pick on bare ground, a delayed select for a unit that stands alone in its hex, an immediate toggle for Shift on a hex with one selectable unit, and the callout for any other coin. As the reference does, a plain click selects a unit only when the hex holds no other unit of any owner, so that the player can see what shares a hex before planning a move.</para>
    /// <para>When to use: On each left click that is not part of a double-click.</para>
    /// <para>Expected outcome: One action.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="click">The facts about the click.</param>
    public static ClickAction Click(ClickInput click)
    {
        if (!click.SelectionEnabled || click.AimOn)
        {
            return ClickAction.Nothing;
        }

        if (!click.HitCoin)
        {
            return ClickAction.PickHex;
        }

        bool oneSelectable = click.SelectableInHex == 1;
        if (click.Shift)
        {
            return oneSelectable ? ClickAction.ToggleSoleUnit : ClickAction.OpenCallout;
        }

        return oneSelectable && click.UnitsInHex == 1 ? ClickAction.SelectSoleUnit : ClickAction.OpenCallout;
    }

    /// <summary>Tells whether a press away from a scheduled callout cancels it.</summary>
    /// <remarks>
    /// <para>Purpose: A press on the spot of the opening click is left for the double-click, and any other press closes the scheduled callout.</para>
    /// <para>When to use: On each press while a callout is scheduled.</para>
    /// <para>Expected outcome: True when the press is outside the tolerance of the opening click.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="anchorX">The screen x of the opening click.</param>
    /// <param name="anchorY">The screen y of the opening click.</param>
    /// <param name="x">The screen x of the press.</param>
    /// <param name="y">The screen y of the press.</param>
    public static bool PressCancelsScheduledCallout(double anchorX, double anchorY, double x, double y) =>
        Math.Abs(x - anchorX) > AnchorTolerancePx || Math.Abs(y - anchorY) > AnchorTolerancePx;
}
