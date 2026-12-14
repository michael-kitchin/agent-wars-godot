using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Playback;

/// <summary>Joins the movers of a moment that travel together.</summary>
/// <remarks>
/// <para>Purpose: Draws a ship and the cargo that the viewer is not told about as one coin, and not as two coins in one place.</para>
/// <para>When to use: By the unit layer for each frame of a playback.</para>
/// <para>Expected outcome: One group for every distinct path, position and opacity, in the order the movers first appear.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MoverGroups
{
    /// <summary>Groups movers that share a path and a moment.</summary>
    /// <remarks>
    /// <para>Purpose: Two movers on the same hexes at the same time, with the same opacity, make one group.</para>
    /// <para>When to use: Once per frame.</para>
    /// <para>Expected outcome: The groups.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="movers">The movers of a moment.</param>
    /// <param name="viewer">The viewer, or null for every side.</param>
    public static ImmutableArray<MoverGroup> Of(IReadOnlyList<PlaybackUnit> movers, SeatId? viewer)
    {
        ArgumentNullException.ThrowIfNull(movers);
        Dictionary<string, List<PlaybackUnit>> byKey = [];
        List<string> order = [];
        foreach (PlaybackUnit mover in movers)
        {
            string key = KeyOf(mover);
            if (!byKey.TryGetValue(key, out List<PlaybackUnit>? list))
            {
                list = [];
                byKey[key] = list;
                order.Add(key);
            }

            list.Add(mover);
        }

        ImmutableArray<MoverGroup>.Builder groups = ImmutableArray.CreateBuilder<MoverGroup>(order.Count);
        foreach (string key in order)
        {
            List<PlaybackUnit> list = byKey[key];
            PlaybackUnit first = list[0];
            groups.Add(new MoverGroup(Board.MapBoard.PileOf(first.Unit.Cell, list.Select(mover => mover.Unit), viewer), first.Path, first.Along, first.Opacity));
        }

        return groups.MoveToImmutable();
    }

    /// <summary>Builds the text that two movers share when they travel together.</summary>
    /// <remarks>
    /// <para>Purpose: Path, position and opacity are the whole identity of a group.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: A string that is equal for movers that travel together.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mover">The mover.</param>
    private static string KeyOf(PlaybackUnit mover) =>
        string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{string.Join(',', mover.Path)}|{mover.Along:R}|{mover.Opacity:R}");
}
