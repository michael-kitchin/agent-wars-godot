using System.Collections.Frozen;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Style;

/// <summary>Finds the flag of a unit's origin in the flag picture.</summary>
/// <remarks>
/// <para>Purpose: A unit carries one code, its birth subdivision or else its country. Some subdivisions have no flag of their own, and some belong to a country whose code differs from the start of theirs, so the atlas falls back through the map's origin areas and never cuts a code apart.</para>
/// <para>When to use: Once per map, when a match is shown. The lookup of a box allocates nothing.</para>
/// <para>Expected outcome: A box for every code, the placeholder's box for a code with no picture.</para>
/// <para>Exceptions: <see cref="InvalidOperationException"/> when the embedded index is missing or empty.</para>
/// </remarks>
public sealed class FlagAtlas
{
    /// <summary>The name of the embedded index.</summary>
    /// <remarks>
    /// <para>Purpose: Locates <c>flags.json</c> in this assembly.</para>
    /// <para>When to use: By <see cref="Load"/>.</para>
    /// <para>Expected outcome: The logical name that the project file gives the resource.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string IndexResourceName = "flags.json";

    /// <summary>The box of each code in the picture.</summary>
    /// <remarks>
    /// <para>Purpose: The lookup by code, ordinal and upper case.</para>
    /// <para>When to use: By <see cref="BoxOf"/>.</para>
    /// <para>Expected outcome: One entry per flag except the placeholder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly FrozenDictionary<string, FlagBox> _boxes;

    /// <summary>The country of each subdivision that the map names.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a subdivision with no flag show its country's flag.</para>
    /// <para>When to use: By <see cref="BoxOf"/>.</para>
    /// <para>Expected outcome: Built once from the map's origin areas.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly FrozenDictionary<string, string> _countryOfSubdivision;

    /// <summary>The box of the placeholder flag.</summary>
    /// <remarks>
    /// <para>Purpose: Shown for an unknown code.</para>
    /// <para>When to use: By <see cref="BoxOf"/>.</para>
    /// <para>Expected outcome: The first box of the picture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly FlagBox _placeholder;

    /// <summary>Creates an atlas from its parts.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the constructor private so that every atlas comes from the index.</para>
    /// <para>When to use: By <see cref="Load"/>.</para>
    /// <para>Expected outcome: An atlas that reads only these values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="boxes">The box of each code.</param>
    /// <param name="countryOfSubdivision">The country of each subdivision.</param>
    /// <param name="placeholder">The placeholder's box.</param>
    private FlagAtlas(FrozenDictionary<string, FlagBox> boxes, FrozenDictionary<string, string> countryOfSubdivision, FlagBox placeholder)
    {
        _boxes = boxes;
        _countryOfSubdivision = countryOfSubdivision;
        _placeholder = placeholder;
    }

    /// <summary>The atlases made so far, one for each map that is still alive.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameMap, FlagAtlas> Made = [];

    /// <summary>Gives the atlas of a map, making it on the first call.</summary>
    /// <remarks>
    /// <para>Purpose: The build popup and the hire panel open often, and each needs the atlas for its flags.</para>
    /// <para>When to use: Where a model needs flags and no longer-lived holder has an atlas.</para>
    /// <para>Expected outcome: The same atlas for the same map.</para>
    /// <para>Exceptions: As <see cref="Load"/>.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    public static FlagAtlas For(GameMap map) => Made.GetValue(map, Load);

    /// <summary>Reads the embedded index and the map's origin areas.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the atlas for one map.</para>
    /// <para>When to use: When a match starts, with the map that it plays on.</para>
    /// <para>Expected outcome: An atlas.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the index is missing or holds no flag.</para>
    /// </remarks>
    /// <param name="map">The map whose origin areas give the country of each subdivision.</param>
    public static FlagAtlas Load(GameMap map)
    {
        using Stream stream = typeof(FlagAtlas).Assembly.GetManifestResourceStream(IndexResourceName)
            ?? throw new InvalidOperationException("The flag index is not embedded.");
        FlagIndex index = JsonSerializer.Deserialize<FlagIndex>(stream)
            ?? throw new InvalidOperationException("The flag index is empty.");
        if (index.Codes.Count == 0 || index.Columns <= 0)
        {
            throw new InvalidOperationException("The flag index holds no flag.");
        }

        Dictionary<string, FlagBox> boxes = new(StringComparer.Ordinal);
        for (int position = 1; position < index.Codes.Count; position++)
        {
            boxes[index.Codes[position]] = BoxAt(index, position);
        }

        Dictionary<string, string> countries = new(StringComparer.Ordinal);
        foreach (OriginArea area in map.OriginAreas.Values)
        {
            if (area.SubdivisionCode is { Length: > 0 } subdivision && area.CountryCode is { Length: > 0 } country)
            {
                countries.TryAdd(subdivision.ToUpperInvariant(), country.ToUpperInvariant());
            }
        }

        return new FlagAtlas(boxes.ToFrozenDictionary(StringComparer.Ordinal), countries.ToFrozenDictionary(StringComparer.Ordinal), BoxAt(index, 0));
    }

    /// <summary>Finds the box to draw for a unit's origin code.</summary>
    /// <remarks>
    /// <para>Purpose: The one lookup the client needs.</para>
    /// <para>When to use: For each unit row.</para>
    /// <para>Expected outcome: The code's own flag, else the flag of the country that the map names for that subdivision, else the placeholder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="originCode">The subdivision or country code, or null or empty when unknown.</param>
    public FlagBox BoxOf(string? originCode)
    {
        if (string.IsNullOrEmpty(originCode))
        {
            return _placeholder;
        }

        string code = originCode.ToUpperInvariant();
        if (_boxes.TryGetValue(code, out FlagBox own))
        {
            return own;
        }

        return _countryOfSubdivision.TryGetValue(code, out string? country) && _boxes.TryGetValue(country, out FlagBox inherited)
            ? inherited
            : _placeholder;
    }

    /// <summary>Works out the box at a position of the picture.</summary>
    /// <remarks>
    /// <para>Purpose: The picture is a grid filled row by row.</para>
    /// <para>When to use: By <see cref="Load"/>.</para>
    /// <para>Expected outcome: The box of the flag at that position.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The index.</param>
    /// <param name="position">The position of the code in the index.</param>
    private static FlagBox BoxAt(FlagIndex index, int position) =>
        new((position % index.Columns) * index.Width, (position / index.Columns) * index.Height, index.Width, index.Height);

    /// <summary>The shape of <c>flags.json</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the index that the flag tool writes.</para>
    /// <para>When to use: By <see cref="Load"/>.</para>
    /// <para>Expected outcome: The box size, the columns and the codes in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class FlagIndex
    {
        /// <summary>The width of every box.</summary>
        /// <remarks>
        /// <para>Purpose: Positions a box.</para>
        /// <para>When to use: By <see cref="BoxAt"/>.</para>
        /// <para>Expected outcome: Pixels.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("width")]
        public int Width { get; init; }

        /// <summary>The height of every box.</summary>
        /// <remarks>
        /// <para>Purpose: Positions a box.</para>
        /// <para>When to use: By <see cref="BoxAt"/>.</para>
        /// <para>Expected outcome: Pixels.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("height")]
        public int Height { get; init; }

        /// <summary>The number of boxes in a row.</summary>
        /// <remarks>
        /// <para>Purpose: Positions a box.</para>
        /// <para>When to use: By <see cref="BoxAt"/>.</para>
        /// <para>Expected outcome: At least one.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("columns")]
        public int Columns { get; init; }

        /// <summary>The code of each box, with the placeholder's empty code first.</summary>
        /// <remarks>
        /// <para>Purpose: The order of the picture.</para>
        /// <para>When to use: By <see cref="Load"/>.</para>
        /// <para>Expected outcome: Upper case codes.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        [JsonPropertyName("codes")]
        public List<string> Codes { get; init; } = [];
    }
}
