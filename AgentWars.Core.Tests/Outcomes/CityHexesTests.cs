using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Outcomes;

/// <summary>Tests the city hex count and the ranking.</summary>
/// <remarks>
/// <para>Purpose: Ports the city hex and tied place cases of the reference's victory rules test.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CityHexesTests
{
    /// <summary>Four hexes for the control map.</summary>
    /// <remarks>
    /// <para>Purpose: Valid resolution 3 cells.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Four hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell[] Hexes = [.. HexGrid.Disk(HexCell.Parse("83391afffffffff"), 1).Take(4)];

    /// <summary>City hexes count only seats that hold urban hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the count case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One for seat 1, none for seat 2 and Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyUrbanHexesOfSeatsCount()
    {
        var control = new Dictionary<HexCell, Owner> { [Hexes[0]] = Owner.Of(new SeatId(1)), [Hexes[1]] = Owner.Of(new SeatId(2)), [Hexes[2]] = Owner.Neutral };
        var infrastructure = new Dictionary<HexCell, HexInfrastructure>
        {
            [Hexes[0]] = new(2, 0, 0), [Hexes[1]] = new(0, 0, 0), [Hexes[2]] = new(4, 0, 0), [Hexes[3]] = new(9, 0, 0),
        };

        var counts = CityHexes.Count(control, infrastructure);

        Assert.Equal(1, counts[new SeatId(1)]);
        Assert.False(counts.ContainsKey(new SeatId(2)));
        Assert.Single(counts);
    }

    /// <summary>Tied city hexes share first place.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the ranking case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Places 1, 1 and 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TiedCityHexesShareFirstPlace()
    {
        SeatId[] seats = [new(1), new(2), new(3)];
        var counts = new Dictionary<SeatId, int> { [seats[0]] = 4, [seats[1]] = 4, [seats[2]] = 1 };

        Assert.Equal([1, 1, 3], CityHexes.Rank(seats, counts).Select(place => place.Place));
        Assert.Equal([1, 1, 1], CityHexes.Rank(seats, new Dictionary<SeatId, int>()).Select(place => place.Place));
    }
}
