using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Map;

/// <summary>Paints sample weather for the map proof.</summary>
/// <remarks>
/// <para>Purpose: A picture of the proof can show every effect side by side.</para>
/// <para>When to use: With <c>weather=</c>.</para>
/// <para>Expected outcome: A weather for each cell, the same on every run.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ProofWeatherField
{
    /// <summary>The hexes around the look that the mixed sample paints.</summary>
    private const int Reach = 6;

    /// <summary>How far south of the look, in hexes, heat begins.</summary>
    private const double HeatSouth = 1.5;

    /// <summary>Half the width, in hexes, of the mild band through the look that keeps rain and snow apart.</summary>
    private const double MildHalfWidth = 0.5;

    /// <summary>Reads the value of <c>weather=</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The four lowercase words of the option.</para>
    /// <para>When to use: While parsing the launch options.</para>
    /// <para>Expected outcome: True and the sample for a known word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The word.</param>
    /// <param name="weather">Receives the sample.</param>
    public static bool TryParse(string value, out ProofWeather weather)
    {
        weather = value switch
        {
            "snow" => ProofWeather.Snow,
            "heat" => ProofWeather.Heat,
            "mixed" => ProofWeather.Mixed,
            _ => ProofWeather.Rain,
        };
        return value is "rain" or "snow" or "heat" or "mixed";
    }

    /// <summary>Gives the weather of a battle's proof, which has one weather.</summary>
    /// <remarks>
    /// <para>Purpose: The mixed sample rains in a battle.</para>
    /// <para>When to use: For a proof that opens a battle.</para>
    /// <para>Expected outcome: The weather of the whole battle map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="weather">The sample.</param>
    public static WeatherState ForBattle(ProofWeather weather) => weather switch
    {
        ProofWeather.Snow => WeatherState.Snow,
        ProofWeather.Heat => WeatherState.Heat,
        _ => WeatherState.Rain,
    };

    /// <summary>Paints the cells of a map.</summary>
    /// <remarks>
    /// <para>Purpose: A single weather covers every cell. The mixed sample lays out heat to the south of the look, rain to its west, snow to its east and a narrow mild band between them, within six hexes of it.</para>
    /// <para>When to use: When the proof shows its map.</para>
    /// <para>Expected outcome: One state for each cell, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells of the surface.</param>
    /// <param name="look">The hex that the proof looks at, or null to take the middle cell.</param>
    /// <param name="weather">The sample.</param>
    public static ImmutableArray<WeatherState> For(ImmutableArray<HexCell> cells, HexCell? look, ProofWeather weather)
    {
        if (weather != ProofWeather.Mixed || cells.IsEmpty)
        {
            WeatherState one = ForBattle(weather);
            return [.. cells.Select(_ => one)];
        }

        HexCell center = look ?? Middle(cells);
        LatLng at = HexGrid.Center(center);
        HashSet<HexCell> near = [.. HexGrid.Disk(center, Reach)];
        double eastShare = Math.Cos(at.Latitude * Math.PI / 180.0);
        double hexSpan = HexGrid.Disk(center, 1)
            .Where(cell => cell != center)
            .Select(cell => HexGrid.Center(cell))
            .Average(point => Math.Sqrt(Math.Pow(point.Latitude - at.Latitude, 2) + Math.Pow(Turn(point.Longitude - at.Longitude) * eastShare, 2)));
        return
        [
            .. cells.Select(cell =>
            {
                if (!near.Contains(cell))
                {
                    return WeatherState.Mild;
                }

                LatLng point = HexGrid.Center(cell);
                double south = (at.Latitude - point.Latitude) / hexSpan;
                double east = Turn(point.Longitude - at.Longitude) * eastShare / hexSpan;
                return south > HeatSouth ? WeatherState.Heat : east < -MildHalfWidth ? WeatherState.Rain : east > MildHalfWidth ? WeatherState.Snow : WeatherState.Mild;
            }),
        ];
    }

    /// <summary>Gives the cell nearest the mean of the cells' centers.</summary>
    /// <param name="cells">The cells, at least one.</param>
    private static HexCell Middle(ImmutableArray<HexCell> cells)
    {
        double latitude = cells.Average(cell => HexGrid.Center(cell).Latitude);
        double longitude = cells.Average(cell => HexGrid.Center(cell).Longitude);
        return cells.MinBy(cell => Math.Pow(HexGrid.Center(cell).Latitude - latitude, 2) + Math.Pow(HexGrid.Center(cell).Longitude - longitude, 2));
    }

    /// <summary>Gives the short way round for a difference of longitudes.</summary>
    /// <param name="degrees">The difference.</param>
    private static double Turn(double degrees) => degrees - (360.0 * Math.Round(degrees / 360.0));
}
