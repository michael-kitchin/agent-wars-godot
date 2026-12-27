using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Pulses the gold selection rings.</summary>
/// <remarks>
/// <para>Purpose: The ring's opacity and scale follow one slow clock (<see cref="SelectionMotion"/>). The opacity is on the shared material and the scale on each visible ring, so a frame writes only while a ring shows.</para>
/// <para>When to use: One for a <see cref="UnitLayer"/>, ticked each frame.</para>
/// <para>Expected outcome: Rings pulse between 0.55 and 1.0 opacity. With no ring, nothing is written.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SelectionPulse
{
    /// <summary>The gold material that every ring shares.</summary>
    private readonly StandardMaterial3D _material;

    /// <summary>The ring's color without the pulse's opacity.</summary>
    private readonly Color _gold;

    /// <summary>The seconds on the pulse's clock.</summary>
    private double _seconds;

    /// <summary>Joins the pulse to the shared ring material.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the material and its gold.</para>
    /// <para>When to use: Once, with the piece kit.</para>
    /// <para>Expected outcome: A pulse that has not run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="material">The shared selection material.</param>
    public SelectionPulse(StandardMaterial3D material)
    {
        _material = material;
        _gold = material.AlbedoColor;
    }

    /// <summary>Advances the clock and writes the pulse.</summary>
    /// <remarks>
    /// <para>Purpose: One material write and one scale write for each visible ring.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: Nothing is written when no ring shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    /// <param name="rings">The pieces whose ring shows.</param>
    public void Tick(double delta, List<UnitPiece> rings)
    {
        if (rings.Count == 0)
        {
            return;
        }

        _seconds += Chrome.MotionSetting.Reduced ? 0.0 : delta;
        _material.AlbedoColor = new Color(_gold, (float)SelectionMotion.RingAlpha(_seconds));
        float scale = (float)SelectionMotion.RingScale(_seconds);
        foreach (UnitPiece stack in rings)
        {
            stack.SetRingPulse(scale);
        }
    }
}
