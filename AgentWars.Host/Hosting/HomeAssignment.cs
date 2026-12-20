using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Scenarios;

namespace AgentWars.Host.Hosting;

/// <summary>Gives the seats that picked no home their homes, after every home that a player picked is set aside.</summary>
/// <remarks>
/// <para>Purpose: The match opening gives a seat with no home the first free one among the seats before it, so an AI seat ahead of a player took the home that the player had picked and the start failed. In a lobby every player picks a home, so the open ones must be chosen from what is left.</para>
/// <para>When to use: By <see cref="MatchBuilder"/> before it makes the opening of a new match from a lobby.</para>
/// <para>Expected outcome: The same list with each empty entry replaced by the first free home, in seat order, skipping the homes without cities until nothing else is left. The picked homes are never moved.</para>
/// <para>Exceptions: None. A picked home that the map does not know, or twice over, stays as it is for the opening to refuse.</para>
/// </remarks>
internal static class HomeAssignment
{
    /// <summary>Fills the empty homes.</summary>
    /// <remarks>
    /// <para>Purpose: Reserves every picked home first and then hands out the rest in seat order, by the opening's own rule.</para>
    /// <para>When to use: Once for each new match.</para>
    /// <para>Expected outcome: One entry for each seat, null only when the map has no home left.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the map is null.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="picked">The home ID that each seat picked, or null or empty for none.</param>
    /// <returns>The home IDs for the opening.</returns>
    public static ImmutableArray<string?> Fill(GameMap map, IReadOnlyList<string?> picked)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(picked);
        HashSet<string> used = new(picked.Select(id => (id ?? string.Empty).Trim()).Where(id => id.Length > 0), StringComparer.Ordinal);
        ImmutableArray<string?>.Builder filled = ImmutableArray.CreateBuilder<string?>(picked.Count);
        foreach (string? id in picked)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                filled.Add(id);
                continue;
            }

            HomeRegion[] free = [.. map.Homes.Where(home => !used.Contains(home.Id))];
            HomeRegion? home = free.FirstOrDefault(candidate => !SeatResolution.CitylessHomeIds.Contains(candidate.Id)) ?? free.FirstOrDefault();
            if (home is not null)
            {
                used.Add(home.Id);
            }

            filled.Add(home?.Id);
        }

        return filled.MoveToImmutable();
    }
}
