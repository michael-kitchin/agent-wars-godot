using System.Globalization;

namespace HexToy.Logic;

/// <summary>Writes the side panel's description of the selection.</summary>
/// <remarks>
/// <para>Purpose: Keeps the wording out of the engine so it can be tested.</para>
/// <para>When to use: After every state change, to refresh the panel.</para>
/// <para>Expected outcome: Plain text with <c>\n</c> line breaks.</para>
/// </remarks>
public static class SelectionText
{
    /// <summary>Describes the selected hex, or says that none is selected.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the coordinates, the distance from the token and whether the token is there. Numbers use the invariant culture.</para>
    /// <para>When to use: Once per state change.</para>
    /// <para>Expected outcome: <c>No hex selected</c>, or a three-line description.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The state is null.</exception>
    public static string Describe(BoardState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Selected is not { } selected)
        {
            return "No hex selected";
        }

        int distance = selected.DistanceTo(state.Token);
        string tokenLine = distance == 0 ? "Token is here" : "Token is elsewhere";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"Hex ({selected.Q}, {selected.R})\nDistance from token: {distance}\n{tokenLine}");
    }
}
