using System.Collections.Immutable;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Draws the words that the order tips name: weather and terrain.</summary>
/// <remarks>
/// <para>Purpose: Electron puts its weather icon before Snow, Rain and Heat and a terrain chip before each terrain word. Every order tip names such words, so one class draws them.</para>
/// <para>When to use: By the blocked tip and the effects tip.</para>
/// <para>Expected outcome: A run for each label, with an icon where the label has one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OrderTipLabels
{
    /// <summary>The order in which Electron lists the terrain and weather words of one line.</summary>
    private static readonly string[] SlowOrder = ["Urban", "Rubble", "Forest", "Coastal", "Mountain", "Wetlands", "Desert", "Arctic", "Snow", "Rain", "Heat"];

    /// <summary>Draws one label.</summary>
    /// <remarks>
    /// <para>Purpose: Weather words carry the weather icon, map-key terrain words their chip, and anything else stays plain.</para>
    /// <para>When to use: For each word of a Slower, Effects, Cover or Blocked line.</para>
    /// <para>Expected outcome: One run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The word, in title case.</param>
    public static TipRun Of(string label) => new(label, Icon: IconOf(label));

    /// <summary>Draws a list of labels, separated by commas.</summary>
    /// <remarks>
    /// <para>Purpose: Electron joins the words of a line with a comma and a space.</para>
    /// <para>When to use: After the labels are sorted.</para>
    /// <para>Expected outcome: The runs of the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="labels">The words.</param>
    public static IEnumerable<TipRun> List(IEnumerable<string> labels) => HexTooltipLine.Joined(labels.Select(label => (IEnumerable<TipRun>)[Of(label)]));

    /// <summary>Sorts slow-terrain words as Electron does.</summary>
    /// <remarks>
    /// <para>Purpose: Urban comes first, then the terrain kinds, then Snow, Rain and Heat. An unknown word goes last, in alphabetical order.</para>
    /// <para>When to use: Before a Slower line is drawn.</para>
    /// <para>Expected outcome: A sorted copy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="labels">The words.</param>
    public static ImmutableArray<string> Sorted(IEnumerable<string> labels) =>
    [
        .. labels
            .OrderBy(label => Priority(label))
            .ThenBy(label => label, StringComparer.InvariantCultureIgnoreCase)
            .ThenBy(label => label, StringComparer.Ordinal),
    ];

    /// <summary>Gives the place of a word in the order of a line.</summary>
    /// <remarks>
    /// <para>Purpose: Words that Electron does not list sort after the listed ones.</para>
    /// <para>When to use: By <see cref="Sorted"/>.</para>
    /// <para>Expected outcome: The index in the list, or 100.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The word.</param>
    private static int Priority(string label)
    {
        int index = Array.IndexOf(SlowOrder, label);
        return index < 0 ? 100 : index;
    }

    /// <summary>Gives the icon of a word.</summary>
    /// <remarks>
    /// <para>Purpose: Matches Electron's weather icons and its terrain chips.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: The icon, or none for a word that has no chip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The word.</param>
    private static TipIcon IconOf(string label) => label.ToLowerInvariant() switch
    {
        "snow" => TipIcon.WeatherSnow,
        "rain" => TipIcon.WeatherRain,
        "heat" => TipIcon.WeatherHeat,
        "water" => TipIcon.SwatchWater,
        "coastal" => TipIcon.SwatchCoastal,
        "wetlands" => TipIcon.SwatchWetlands,
        "plains" => TipIcon.SwatchPlains,
        "forest" => TipIcon.SwatchForest,
        "mountain" => TipIcon.SwatchMountain,
        "desert" => TipIcon.SwatchDesert,
        "arctic" => TipIcon.SwatchArctic,
        "urban" => TipIcon.SwatchUrban,
        "rubble" => TipIcon.SwatchRubble,
        _ => TipIcon.None,
    };
}
