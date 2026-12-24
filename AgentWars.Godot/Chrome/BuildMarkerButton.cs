using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>A build marker's button, which leaves a point to the coin that stands over it.</summary>
/// <remarks>
/// <para>Purpose: The coins are cut out of the markers' pixels (<see cref="CoinMask"/>), so a click on such a coin must reach the coin and not the marker.</para>
/// <para>When to use: By <see cref="BuildMarkerLayer"/> for each marker.</para>
/// <para>Expected outcome: The button takes a point only where no coin or stem is cut out of it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="mask">The mask of the marker layer.</param>
internal sealed partial class BuildMarkerButton(CoinMask mask) : Button
{
    /// <summary>Makes a button with no mask, which Godot needs for every node type.</summary>
    /// <remarks>
    /// <para>Purpose: Godot may make a node of this type itself.</para>
    /// <para>When to use: Never in code: use the constructor that takes the mask.</para>
    /// <para>Expected outcome: A button whose mask covers nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BuildMarkerButton()
        : this(new CoinMask())
    {
    }

    /// <summary>Tells Godot whether the button holds a point.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves the points inside a cut to the map below.</para>
    /// <para>When to use: Called by the engine for the pointer.</para>
    /// <para>Expected outcome: True inside the button and outside every cut.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point, in the button's own coordinates.</param>
    public override bool _HasPoint(Vector2 point) => new Rect2(Vector2.Zero, Size).HasPoint(point) && !mask.Covers(GetGlobalTransform() * point);
}
