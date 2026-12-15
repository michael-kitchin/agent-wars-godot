using AgentWars.Presentation.Names;
using static AgentWars.Presentation.Tests.Names.PlaceNameTestData;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Tests the match of state names with city names, ported from <c>mapLabelCityNames.test.ts</c>.</summary>
/// <remarks>
/// <para>Purpose: A state that bears the name of a city in view is not drawn. The reference's sixth case reads a renderer source file, which has no counterpart here, so it is skipped.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CityNameMatchTests
{
    /// <summary>Names match across accents and case only</summary>
    /// <remarks>
    /// <para>Purpose: Quebec and Québec are the same place, Aichi and Aichi Prefecture are not</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The pairs of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NamesMatchAcrossAccentsAndCaseOnly()
    {
        Assert.Equal(CityNameMatch.Normalize("Québec"), CityNameMatch.Normalize("Quebec"));
        Assert.Equal(CityNameMatch.Normalize("Bogotá"), CityNameMatch.Normalize("Bogota"));
        Assert.Equal(CityNameMatch.Normalize("M'Sila"), CityNameMatch.Normalize("M'sila"));
        Assert.NotEqual(CityNameMatch.Normalize("Aichi Prefecture"), CityNameMatch.Normalize("Aichi"));
    }

    /// <summary>A tied label counts each city and a slash inside a name does not split</summary>
    /// <remarks>
    /// <para>Purpose: A cell with two cities is written Alpha / Beta</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two names, and one name for Londonderry/Derry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATiedLabelCountsEachCityAndASlashInsideANameDoesNotSplit()
    {
        Assert.Equal(["Alpha", "Beta"], CityNameMatch.NamesIn("Alpha / Beta"));
        Assert.Equal(["Londonderry/Derry"], CityNameMatch.NamesIn("Londonderry/Derry"));
    }

    /// <summary>A center outside the view does not count</summary>
    /// <remarks>
    /// <para>Purpose: A city that is not in view must not hide a state</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The edges count, a pixel beyond does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACenterOutsideTheViewDoesNotCount()
    {
        Assert.True(CityNameMatch.CenterIsInView(0, 50, 100, 50));
        Assert.False(CityNameMatch.CenterIsInView(-1, 25, 100, 50));
        Assert.False(CityNameMatch.CenterIsInView(50, 51, 100, 50));
    }

    /// <summary>Only a state name is removed</summary>
    /// <remarks>
    /// <para>Purpose: A country or a continent with a city's name stays</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The state Oaxaca goes, Jalisco, the country and the continent stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAStateNameIsRemoved()
    {
        PlaceNameFeature[] features =
        [
            Feature("1", PlaceNameKind.State, [Anchor(0, 0, 1)], "Oaxaca"),
            Feature("2", PlaceNameKind.State, [Anchor(0, 0, 1)], "Jalisco"),
            Feature("3", PlaceNameKind.Country, [Anchor(0, 0, 1)], "Oaxaca"),
            Feature("4", PlaceNameKind.Continent, [Anchor(0, 0, 1)], "Oaxaca"),
        ];
        IReadOnlyList<PlaceNameFeature> kept = CityNameMatch.WithoutStatesNamedForCities(features, new HashSet<string>(StringComparer.Ordinal) { CityNameMatch.Normalize("OAXACA") });
        Assert.Equal([features[1], features[2], features[3]], kept);
    }

    /// <summary>An empty city set keeps every feature</summary>
    /// <remarks>
    /// <para>Purpose: With no city in view nothing is dropped</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The one state stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyCitySetKeepsEveryFeature()
    {
        PlaceNameFeature[] features = [Feature("1", PlaceNameKind.State, [Anchor(0, 0, 1)], "Oaxaca")];
        Assert.Equal(features, CityNameMatch.WithoutStatesNamedForCities(features, new HashSet<string>(StringComparer.Ordinal)));
    }
}
