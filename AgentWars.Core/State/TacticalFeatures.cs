namespace AgentWars.Core.State;

/// <summary>The infrastructure features that one tactical cell has.</summary>
/// <remarks>
/// <para>Purpose: A damaged cell keeps the features that were not hit, so its flags are stored with it.</para>
/// <para>When to use: In <see cref="MatchState.Rubble"/> and by the damage rules.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsUrban">Whether the cell counts as a city cell.</param>
/// <param name="IsAirport">Whether the cell has a major airport.</param>
/// <param name="IsSeaport">Whether the cell has a major seaport.</param>
public readonly record struct TacticalFeatures(bool IsUrban, bool IsAirport, bool IsSeaport)
{
    /// <summary>Tells whether the cell has no feature left.</summary>
    /// <remarks>
    /// <para>Purpose: A cell without features adds nothing to the counts.</para>
    /// <para>When to use: When counting.</para>
    /// <para>Expected outcome: True when all three flags are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsNone => !IsUrban && !IsAirport && !IsSeaport;
}
