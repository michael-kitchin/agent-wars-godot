using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>A magnifier button that also takes a click just beside it.</summary>
/// <remarks>
/// <para>Purpose: The reference grows the click area of its tactical entry buttons by 6 pixels on each side (<c>TACTICAL_ENTRY_HIT_PAD_PX</c>). The button is small and stands between units, and without the margin a near miss selects a unit, which then blocks the marker.</para>
/// <para>When to use: Made by <see cref="BattleMarkerLayer"/>.</para>
/// <para>Expected outcome: The button looks as any other, and presses up to 6 pixels outside its edge.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BattleMarkerButton : Button
{
    private const float HitPad = 6f;

    /// <summary>Makes a marker button.</summary>
    /// <remarks>
    /// <para>Purpose: Opts the marker out of the interface's button floor, because it is drawn on the map and not in a panel.</para>
    /// <para>When to use: By <see cref="BattleMarkerLayer"/>.</para>
    /// <para>Expected outcome: A button in the free group, before it enters the tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleMarkerButton()
    {
        AddToGroup(Chrome.ButtonFloor.FreeGroup);
    }

    /// <summary>Tells whether a point counts as on the button.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the margin to the button's own rectangle.</para>
    /// <para>When to use: Called by the engine for each click and hover.</para>
    /// <para>Expected outcome: True inside the rectangle grown by the margin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point, from the button's upper left corner.</param>
    public override bool _HasPoint(Vector2 point) => new Rect2(Vector2.Zero, Size).Grow(HitPad).HasPoint(point);
}
