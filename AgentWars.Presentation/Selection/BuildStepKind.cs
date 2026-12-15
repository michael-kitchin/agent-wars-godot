namespace AgentWars.Presentation.Selection;

/// <summary>What a click on a build marker asks the client to do.</summary>
/// <remarks>
/// <para>Purpose: Names the outcomes of <see cref="BuildSelection.Click"/>.</para>
/// <para>When to use: Read <see cref="BuildStep.Kind"/>.</para>
/// <para>Expected outcome: One value for each outcome.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BuildStepKind
{
    /// <summary>Close the popup and clear the selection.</summary>
    Close,

    /// <summary>Show the single-hex popup of the step's anchor.</summary>
    OneHex,

    /// <summary>Show the multi-hex popup, anchored at the step's hex.</summary>
    ManyHexes,
}
