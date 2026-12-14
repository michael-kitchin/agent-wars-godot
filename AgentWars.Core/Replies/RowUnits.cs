using AgentWars.Core.State;

namespace AgentWars.Core.Replies;

/// <summary>Finds the unit a row names by the text the model wrote.</summary>
/// <remarks>
/// <para>Purpose: A reference unit ID is a string compared as it stands. A model may write an ID that no unit has, or one with other spacing, and neither is found.</para>
/// <para>When to use: By the steps that apply the rows of a reply.</para>
/// <para>Expected outcome: The unit, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class RowUnits
{
    /// <summary>Finds a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the ID text exactly, as <c>state.units.find((unit) =&gt; unit.id === id)</c> does.</para>
    /// <para>When to use: For each row that names a unit.</para>
    /// <para>Expected outcome: The unit, or null when none has this ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state to search.</param>
    /// <param name="text">The ID as written.</param>
    public static MatchUnit? Find(MatchState state, string text) =>
        state.Units.FirstOrDefault(unit => string.Equals(unit.Id.ToString(), text, StringComparison.Ordinal));
}
