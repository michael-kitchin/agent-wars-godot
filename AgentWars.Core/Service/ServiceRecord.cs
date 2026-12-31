using System.Collections.Immutable;
using System.Text.Json.Serialization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Service;

/// <summary>What one unit has done in a match.</summary>
/// <remarks>
/// <para>Purpose: The counts and honors that earn a unit its rank and fill its service tip. Records are compared by value, with the two lists by their items.</para>
/// <para>When to use: Read one with <see cref="ServiceLookup.Of"/>. Only the rules write them.</para>
/// <para>Expected outcome: A member that holds nothing is left out of the JSON of views, births and match files, so that many short records stay small.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ServiceRecord
{
    /// <summary>The record of a unit that has done nothing.</summary>
    public static ServiceRecord Empty { get; } = new();

    /// <summary>The last turn in which a fight under fire was counted, which keeps <see cref="FightsUnderFire"/> to one a turn.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int LastUnderFireTurn { get; init; }

    /// <summary>The turns in which the unit fought.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Fights { get; init; }

    /// <summary>The turns in which the unit fought under fire.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int FightsUnderFire { get; init; }

    /// <summary>The enemy units that the unit had a part in destroying.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Kills { get; init; }

    /// <summary>The hits that the unit took and survived.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int HitsTaken { get; init; }

    /// <summary>The farthest the unit has been from where it started, in hexes.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Farthest { get; init; }

    /// <summary>The air drops that the unit made.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Drops { get; init; }

    /// <summary>The land units that the carrier has landed.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int UnitsLanded { get; init; }

    /// <summary>The strikes and drops that the unit flew.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Sorties { get; init; }

    /// <summary>The city cells that the unit's strikes destroyed.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int CityCellsDestroyed { get; init; }

    /// <summary>The strategic turn of the last fight counted, which keeps <see cref="Fights"/> to one a turn.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int LastFoughtTurn { get; init; }

    /// <summary>The hexes of the cities that the unit helped to take, newest first.</summary>
    public ImmutableArray<HexCell> Honors { get; init; } = [];

    /// <summary>Where a hired unit came from.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public HireOrigin Hire { get; init; }

    /// <summary>The seats that held the unit before its owner, in order.</summary>
    public ImmutableArray<SeatId> FormerSeats { get; init; } = [];

    /// <summary>Where the unit boarded its carrier, or null. Bookkeeping that is never shown.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public Boarding? Aboard { get; init; }

    /// <summary>The turn that a pending battle from the Ready list belongs to, or null. Bookkeeping that is never shown.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int? BattleTurn { get; init; }

    /// <summary>Counts the sides that the unit has served.</summary>
    /// <remarks>
    /// <para>Purpose: The one count behind the tip's served sides, so every reader agrees. Neutral is no side.</para>
    /// <para>When to use: With the unit's present owner.</para>
    /// <para>Expected outcome: The distinct seats among the former seats and the owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The present owner.</param>
    public int SidesServed(Owner owner) => (owner.Seat is { } seat && !FormerSeats.Contains(seat) ? 1 : 0) + FormerSeats.Distinct().Count();

    /// <summary>Says whether two records hold the same facts.</summary>
    /// <param name="other">The other record.</param>
    /// <returns>True when every member is equal, the lists item by item.</returns>
    public bool Equals(ServiceRecord? other) =>
        other is not null
        && (LastUnderFireTurn, Fights, FightsUnderFire, Kills, HitsTaken, Farthest) == (other.LastUnderFireTurn, other.Fights, other.FightsUnderFire, other.Kills, other.HitsTaken, other.Farthest)
        && (Drops, UnitsLanded, Sorties, CityCellsDestroyed, LastFoughtTurn) == (other.Drops, other.UnitsLanded, other.Sorties, other.CityCellsDestroyed, other.LastFoughtTurn)
        && (Hire, Aboard, BattleTurn) == (other.Hire, other.Aboard, other.BattleTurn)
        && Honors.SequenceEqual(other.Honors)
        && FormerSeats.SequenceEqual(other.FormerSeats);

    /// <summary>Gives a hash that agrees with <see cref="Equals(ServiceRecord?)"/>.</summary>
    /// <returns>The hash.</returns>
    public override int GetHashCode()
    {
        var hash = default(HashCode);
        hash.Add((LastUnderFireTurn, Fights, FightsUnderFire, Kills, HitsTaken, Farthest));
        hash.Add((Drops, UnitsLanded, Sorties, CityCellsDestroyed, LastFoughtTurn));
        hash.Add((Hire, Aboard, BattleTurn));
        foreach (HexCell honor in Honors)
        {
            hash.Add(honor);
        }

        foreach (SeatId seat in FormerSeats)
        {
            hash.Add(seat);
        }

        return hash.ToHashCode();
    }
}
