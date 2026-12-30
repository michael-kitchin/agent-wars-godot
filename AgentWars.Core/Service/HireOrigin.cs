namespace AgentWars.Core.Service;

/// <summary>Where a hired unit came from.</summary>
/// <remarks>
/// <para>Purpose: A service record says whether a mercenary was raised new or hired from Neutral.</para>
/// <para>When to use: On a <see cref="ServiceRecord"/>.</para>
/// <para>Expected outcome: <see cref="None"/> for a unit that was not hired.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum HireOrigin
{
    /// <summary>The unit was not hired.</summary>
    None = 0,

    /// <summary>The unit was raised new for a fee.</summary>
    Raised = 1,

    /// <summary>The unit was hired out of Neutral's forces.</summary>
    HiredFromNeutral = 2,
}
