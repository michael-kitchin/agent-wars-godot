using System.Globalization;
using System.Text;

namespace AgentWars.Presentation.Names;

/// <summary>Matches state names with the names of the cities in view.</summary>
/// <remarks>
/// <para>Purpose: Port of the reference's <c>mapLabelCityNames.ts</c>. A state that has the name of a city in view is not drawn, because the city's name already says it. Names match across accents and case only.</para>
/// <para>When to use: When the names of a frame are worked out, after the city names are known.</para>
/// <para>Expected outcome: Pure functions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CityNameMatch
{
    /// <summary>Gives the key by which two spellings of a place name are the same.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>normalizedPlaceName</c>. Compatibility decomposition (FormKD), the combining marks dropped, lower case in the invariant culture and trimmed. JavaScript compares with <c>localeCompare</c> nowhere here, so ordinal comparison of the keys is exact.</para>
    /// <para>When to use: For each city name in view and each state name.</para>
    /// <para>Expected outcome: The key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    public static string Normalize(string name)
    {
        var text = new StringBuilder(name.Length);
        foreach (char letter in name.Normalize(NormalizationForm.FormKD))
        {
            UnicodeCategory category = char.GetUnicodeCategory(letter);
            if (category is not (UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark))
            {
                text.Append(letter);
            }
        }

        return text.ToString().ToLowerInvariant().Trim();
    }

    /// <summary>Splits the label of a cell into the names of its cities.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>cityNamesInOverlayLabel</c>. A cell that holds several cities is tied as <c>Alpha / Beta</c>, and a slash inside a name does not split it.</para>
    /// <para>When to use: For the label of each city cell in view.</para>
    /// <para>Expected outcome: The trimmed, non-empty parts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label.</param>
    public static IReadOnlyList<string> NamesIn(string label) =>
        [.. label.Split(" / ").Select(part => part.Trim()).Where(part => part.Length > 0)];

    /// <summary>Tells whether the middle of a city is inside the view.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>cityCenterIsInView</c>. A city whose middle is outside does not hide a state.</para>
    /// <para>When to use: For each city cell in view.</para>
    /// <para>Expected outcome: True when the point is in the rectangle, edges included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The middle's x in pixels.</param>
    /// <param name="y">The middle's y in pixels.</param>
    /// <param name="width">The view's width.</param>
    /// <param name="height">The view's height.</param>
    public static bool CenterIsInView(double x, double y, double width, double height) => x >= 0 && x <= width && y >= 0 && y <= height;

    /// <summary>Drops the states that are named for a city in view.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>withoutStatesNamedForCities</c>. Only states are dropped, and the other features keep their order.</para>
    /// <para>When to use: On the candidates of a frame.</para>
    /// <para>Expected outcome: A new list, equal to the input when there are no city names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="features">The candidates.</param>
    /// <param name="cityKeys">The normalized names of the cities in view.</param>
    public static IReadOnlyList<PlaceNameFeature> WithoutStatesNamedForCities(IReadOnlyList<PlaceNameFeature> features, IReadOnlySet<string> cityKeys) =>
        cityKeys.Count == 0
            ? [.. features]
            : [.. features.Where(feature => feature.Kind != PlaceNameKind.State || !cityKeys.Contains(Normalize(feature.Name)))];
}
