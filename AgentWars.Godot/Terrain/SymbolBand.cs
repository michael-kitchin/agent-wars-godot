using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>Keeps the state of the band where symbols stand raised.</summary>
/// <remarks>
/// <para>Purpose: The raised symbol shows only where a coin is big enough on the screen, and only once the meshes are ready. This holds the state with its hysteresis and says when it changed, so the pool is walked only then.</para>
/// <para>When to use: One for a <see cref="UnitLayer"/>, asked each frame.</para>
/// <para>Expected outcome: <see cref="Raised"/> follows <see cref="SymbolDetail"/>, and stays false when <see cref="LookEffect.Symbols"/> is off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SymbolBand
{
    /// <summary>Whether symbols stand raised.</summary>
    public bool Raised { get; private set; }

    /// <summary>Works out the state for a coin's size and says whether it changed.</summary>
    /// <remarks>
    /// <para>Purpose: A caller walks the pool only when this answers true.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True when <see cref="Raised"/> changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kit">The coin kit, which says when its meshes are ready.</param>
    /// <param name="coinPixels">The coin's diameter on the screen.</param>
    public bool Update(UnitCoinKit kit, double coinPixels)
    {
        bool raised = LookSwitches.IsOn(LookEffect.Symbols) && kit.ReliefReady && SymbolDetail.Raised(Raised, coinPixels);
        if (raised == Raised)
        {
            return false;
        }

        Raised = raised;
        return true;
    }
}
