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
        Dictionary<PlaybackUnit, List<PlaybackUnit>> together = new(TravelsTogether.Instance);
        List<List<PlaybackUnit>> order = [];
        foreach (PlaybackUnit mover in movers)
        {
            if (!together.TryGetValue(mover, out List<PlaybackUnit>? list))
            {
                list = [];
                together[mover] = list;
                order.Add(list);
            }

            list.Add(mover);
        }

        ImmutableArray<MoverGroup>.Builder groups = ImmutableArray.CreateBuilder<MoverGroup>(order.Count);
        foreach (List<PlaybackUnit> list in order)
        {
            PlaybackUnit first = list[0];
            groups.Add(new MoverGroup(Board.MapBoard.PileOf(first.Unit.Cell, list.Select(mover => mover.Unit), viewer), first.Path, first.Along, first.Opacity) { Flies = first.Flies });
        }

        return groups.MoveToImmutable();
    }

    /// <summary>Tells whether two movers travel together.</summary>
    /// <remarks>
    /// <para>Purpose: Path, position and opacity are the whole identity of a group. Comparing them makes no text for each mover of each frame.</para>
    /// <para>When to use: As the key comparer of <see cref="Of"/>.</para>
    /// <para>Expected outcome: Equal for movers on the same hexes at the same place and opacity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class TravelsTogether : IEqualityComparer<PlaybackUnit>
    {
        /// <summary>The one comparer.</summary>
        public static readonly TravelsTogether Instance = new();

        /// <inheritdoc/>
        public bool Equals(PlaybackUnit? x, PlaybackUnit? y) =>
            ReferenceEquals(x, y) || (x is not null && y is not null && x.Along.Equals(y.Along) && x.Opacity.Equals(y.Opacity) && x.Flies == y.Flies && x.Path.AsSpan().SequenceEqual(y.Path.AsSpan()));

        /// <inheritdoc/>
        public int GetHashCode(PlaybackUnit obj) => HashCode.Combine(obj.Path.Length, obj.Path[0], obj.Path[^1], obj.Along, obj.Opacity);
    }
}
