using AgentWars.Core.State;

namespace AgentWars.Host.Sessions;

/// <summary>Applies a change of the Sight cues option to a state.</summary>
/// <remarks>
/// <para>Purpose: Turning the option on during a match, after it was off, clears the memory of what the seats saw first, as the reference does.</para>
/// <para>When to use: When the host seat changes the options.</para>
/// <para>Expected outcome: A null value keeps the option. Turning it on from off clears the memory, and any other change leaves it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SightCueOptionChange
{
    /// <summary>Applies the change.</summary>
    /// <remarks>
    /// <para>Purpose: The one place where the option is set after the match began.</para>
    /// <para>When to use: In the change that is applied to the match and to the keeper's planning base.</para>
    /// <para>Expected outcome: The state with the option as chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="sightCues">The chosen value, or null to keep it.</param>
    public static MatchState Apply(MatchState state, bool? sightCues)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (sightCues is not { } on || on == state.Settings.SightCues)
        {
            return state;
        }

        MatchState changed = state with { Settings = state.Settings with { SightCues = on } };
        return on ? changed with { SightCueMemory = changed.SightCueMemory.Clear() } : changed;
    }
}
