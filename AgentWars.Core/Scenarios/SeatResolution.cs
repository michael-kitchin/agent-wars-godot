using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Scenarios;

/// <summary>Turns the seat requests of a new match into seats.</summary>
/// <remarks>
/// <para>Purpose: Checks the count, assigns each seat a home, a code, a cleaned nickname and a doctrine. Seats keep the order of the request, because every seat is a peer and the host sets the order. The reference moves its one human to the front, but its own screen always lists the human first or no human, so every match it can start gives the same seats here.</para>
/// <para>When to use: By <c>MatchSetup.Create</c>.</para>
/// <para>Expected outcome: The seats in seat order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SeatResolution
{
    /// <summary>The step between the doctrine seeds of two seats.</summary>
    /// <remarks>
    /// <para>Purpose: The reference seeds seat n's doctrine draw with the match seed plus n times this number.</para>
    /// <para>When to use: By <see cref="DoctrineFor"/>.</para>
    /// <para>Expected outcome: 104729.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const uint DoctrineSeedStep = 104729;

    /// <summary>The homes that no seat gets unless it asks for them.</summary>
    /// <remarks>
    /// <para>Purpose: These homes hold no urban cell, so a seat that starts there is knocked out at the end of the first turn. Antarctica comes first on the global map, and the reference also leaves it out when a match starts without chosen homes.</para>
    /// <para>When to use: By <see cref="ChooseHome"/>, for a seat that names no home, and by the new-game screen for the same choice.</para>
    /// <para>Expected outcome: The IDs of the homes on the global map that have no urban cell. No regional map has such a home, which a core test checks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableHashSet<string> CitylessHomeIds = ["Antarctica", "Micronesia", "Polynesia"];

    /// <summary>The doctrines in the order that a draw indexes.</summary>
    /// <remarks>
    /// <para>Purpose: Aggressive, balanced, cautious.</para>
    /// <para>When to use: By <see cref="DoctrineFor"/>.</para>
    /// <para>Expected outcome: Three doctrines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Doctrine[] Drawn = [Doctrine.Aggressive, Doctrine.Balanced, Doctrine.Cautious];

    /// <summary>Resolves the seat requests.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the count limit of the map, then goes through the seats once in order.</para>
    /// <para>When to use: By <c>MatchSetup.Create</c>.</para>
    /// <para>Expected outcome: One seat for each request.</para>
    /// </remarks>
    /// <exception cref="ArgumentException">The count is outside the map's limits, a home is unknown or taken, no home is left, or a seat kind or doctrine choice is unknown.</exception>
    /// <param name="map">The loaded map.</param>
    /// <param name="request">The match request.</param>
    /// <param name="seed">The match seed.</param>
    /// <param name="random">The random sources.</param>
    public static ImmutableArray<MatchSeat> Resolve(GameMap map, NewMatchRequest request, uint seed, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Resolving {0} seats on {1}", request.Seats.Length, map.Profile.Id);
        int count = request.Seats.Length;
        if (count < SeatList.MinSeats || count > map.Profile.MaxSides)
        {
            throw new ArgumentException($"{map.Profile.DisplayName} takes {SeatList.MinSeats} to {map.Profile.MaxSides} sides, not {count}.", nameof(request));
        }

        if (request.Seats.Any(seat => !Enum.IsDefined(seat.Kind)))
        {
            // The side codes read every kind but human as an AI, so two seats could end up with one code.
            throw new ArgumentException("A seat is neither a human nor an AI seat.", nameof(request));
        }

        ImmutableArray<SideCode> codes = SideCode.ForSeats([.. request.Seats.Select(seat => seat.Kind)]);
        HashSet<string> used = new(StringComparer.Ordinal);
        ImmutableArray<MatchSeat>.Builder seats = ImmutableArray.CreateBuilder<MatchSeat>(count);
        for (int index = 0; index < count; index++)
        {
            SeatRequest asked = request.Seats[index];
            HomeRegion home = ChooseHome(map, asked.HomeId, used);
            seats.Add(new MatchSeat(new SeatId(index + 1), asked.Kind, codes[index], home, DoctrineFor(asked, index + 1, seed, random))
            {
                Nickname = asked.Kind == SeatKind.Human
                    ? Nicknames.Normalize(asked.Nickname) is { Length: > 0 } cleaned ? cleaned : null
                    : Nicknames.ForAiSeat(asked.Nickname, home.DisplayName),
            });
        }

        return seats.MoveToImmutable();
    }

    /// <summary>Picks the home of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: A named home must exist and must not be taken. A seat that names no home gets the first one that no earlier seat has, and Antarctica only when nothing else is left.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The home, which is added to the used set.</para>
    /// </remarks>
    /// <exception cref="ArgumentException">The home is unknown or taken, or none is left.</exception>
    /// <param name="map">The loaded map.</param>
    /// <param name="requested">The requested home ID, which is trimmed.</param>
    /// <param name="used">The IDs of the homes that earlier seats hold.</param>
    private static HomeRegion ChooseHome(GameMap map, string? requested, HashSet<string> used)
    {
        string id = (requested ?? string.Empty).Trim();
        HomeRegion? chosen;
        if (id.Length > 0)
        {
            chosen = map.Homes.FirstOrDefault(home => string.Equals(home.Id, id, StringComparison.Ordinal))
                ?? throw new ArgumentException($"'{id}' is not a home region of {map.Profile.DisplayName}.");
            if (used.Contains(chosen.Id))
            {
                throw new ArgumentException($"Each side needs a different home region, and '{chosen.DisplayName}' is taken.");
            }
        }
        else
        {
            HomeRegion[] free = [.. map.Homes.Where(home => !used.Contains(home.Id))];
            chosen = free.FirstOrDefault(home => !CitylessHomeIds.Contains(home.Id))
                ?? free.FirstOrDefault()
                ?? throw new ArgumentException($"{map.Profile.DisplayName} has no home region left for another side.");
        }

        used.Add(chosen.Id);
        return chosen;
    }

    /// <summary>Gives the doctrine of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Null for a human. For an AI the choice, and for Random a draw from a stream seeded with the match seed plus the seat number times 104729, indexing aggressive, balanced, cautious.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The doctrine, or null.</para>
    /// </remarks>
    /// <param name="asked">The seat's request.</param>
    /// <param name="seatNumber">The seat number from 1.</param>
    /// <param name="seed">The match seed.</param>
    /// <param name="random">The random sources.</param>
    /// <exception cref="ArgumentException">The choice is not a doctrine choice.</exception>
    private static SeatDoctrine? DoctrineFor(SeatRequest asked, int seatNumber, uint seed, IRandomSources random)
    {
        if (asked.Kind == SeatKind.Human)
        {
            return null;
        }

        return new SeatDoctrine(asked.Doctrine, asked.Doctrine switch
        {
            DoctrineChoice.Aggressive => Doctrine.Aggressive,
            DoctrineChoice.Balanced => Doctrine.Balanced,
            DoctrineChoice.Cautious => Doctrine.Cautious,
            DoctrineChoice.Random => DrawDoctrine(seatNumber, seed, random),
            _ => throw new ArgumentException($"'{asked.Doctrine}' is not a doctrine choice."),
        });
    }

    /// <summary>Draws the doctrine of a seat that asked for a random one.</summary>
    /// <remarks>
    /// <para>Purpose: Draws once from the seat's own stream, so one seat's draw does not depend on another's.</para>
    /// <para>When to use: By <see cref="DoctrineFor"/>.</para>
    /// <para>Expected outcome: The reference's doctrine for the same seed and seat number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatNumber">The seat number from 1.</param>
    /// <param name="seed">The match seed.</param>
    /// <param name="random">The random sources.</param>
    private static Doctrine DrawDoctrine(int seatNumber, uint seed, IRandomSources random)
    {
        double draw = random.Open(new RandomSequence(RandomPurpose.Doctrine, unchecked(seed + ((uint)seatNumber * DoctrineSeedStep)))).NextDouble();
        return Drawn[(int)Math.Floor(draw * Drawn.Length)];
    }
}
