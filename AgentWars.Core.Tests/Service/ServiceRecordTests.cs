using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Service;

/// <summary>Equality and JSON of a service record.</summary>
public sealed class ServiceRecordTests
{
    /// <summary>Two records built apart with equal lists are equal and hash alike.</summary>
    [Fact]
    public void RecordsWithEqualListsAreEqual()
    {
        static ServiceRecord Make() => new() { Fights = 2, Honors = [HexCell.Parse("831f9dfffffffff")], FormerSeats = [new SeatId(2)] };

        Assert.Equal(Make(), Make());
        Assert.Equal(Make().GetHashCode(), Make().GetHashCode());
        Assert.NotEqual(Make(), Make() with { Honors = [] });
        Assert.NotEqual(Make(), Make() with { FormerSeats = [new SeatId(3)] });
    }

    /// <summary>An empty record writes no count, origin or bookkeeping, and reads back empty.</summary>
    [Fact]
    public void AnEmptyRecordWritesNoScalar()
    {
        string json = JsonSerializer.Serialize(ServiceRecord.Empty, ViewJson.Options);

        using (JsonDocument document = JsonDocument.Parse(json))
        {
            Assert.All(document.RootElement.EnumerateObject(), member => Assert.Equal(JsonValueKind.Array, member.Value.ValueKind));
        }

        Assert.Equal(ServiceRecord.Empty, JsonSerializer.Deserialize<ServiceRecord>(json, ViewJson.Options));
    }
}
