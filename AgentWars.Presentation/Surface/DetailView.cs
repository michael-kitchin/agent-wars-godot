namespace AgentWars.Presentation.Surface;

/// <summary>Decides when the map shows its detail view.</summary>
/// <remarks>
/// <para>Purpose: The reference switches to its detail view when the hex in the middle of the view fills 80 percent of it, and back at 70 percent. <see cref="CloseViewGate"/> keeps those numbers where the camera can reach them. This class feeds it the span of the middle hex, capped at <see cref="MaxSpan"/>, because the projection stretches hexes near the poles up to 30 times and an uncapped span would start the detail view far out and ask for the lines of half a map.</para>
/// <para>When to use: Each frame that the camera's pose or the middle hex changed.</para>
/// <para>Expected outcome: A switch with hysteresis whose state survives a change of the middle hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DetailView
{
    /// <summary>The largest span that the gate uses, in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Even a stretched hex starts the detail view at distance 30 or nearer.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: 26.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double MaxSpan = 26.5;

    /// <summary>The span used when the middle of the view has no hex.</summary>
    private readonly double _medianSpan;

    /// <summary>The hysteresis.</summary>
    private readonly CloseViewGate _gate = new();

    /// <summary>Creates the view for a map.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers the span of an ordinary hex of the map, for the times when the middle shows no hex.</para>
    /// <para>When to use: Once for each map.</para>
    /// <para>Expected outcome: A view that is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="medianSpan">The median span of the map's strategic hexes.</param>
    public DetailView(double medianSpan)
    {
        _medianSpan = medianSpan;
    }

    /// <summary>Gives whether the detail view is on.</summary>
    /// <remarks>
    /// <para>Purpose: Works out the gate's two limits from the span and the largest fill the camera reaches, and updates the gate with the fill now.</para>
    /// <para>When to use: Each frame that the pose changed.</para>
    /// <para>Expected outcome: On at distance 22.2 or nearer and off at 25.3 or farther for an ordinary hex, and nearer in for a stretched one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="span">The span of the hex in the middle of the view, or null when it has none.</param>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="aspect">The window's width over its height.</param>
    public bool Update(double? span, double distance, double aspect)
    {
        double used = Math.Min(span ?? _medianSpan, MaxSpan);
        double maxFill = CloseViewGate.Fill(used, CameraPose.MinDistance, aspect);
        return _gate.Update(CloseViewGate.Fill(used, distance, aspect), maxFill);
    }
}
