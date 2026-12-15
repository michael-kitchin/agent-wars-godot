using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Writes the Control line of a hex tooltip.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's control label: the controller, then the homes of the hex.</para>
/// <para>When to use: By <see cref="HexTooltip"/>.</para>
/// <para>Expected outcome: The label Electron writes, with Unknown where fog hides the owner.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HexTooltipControl
{
    /// <summary>The word for a controller that the viewer may not know.</summary>
    /// <remarks>
    /// <para>Purpose: Fog never reveals ownership that the viewer has not earned.</para>
    /// <para>When to use: By <see cref="Label"/>.</para>
    /// <para>Expected outcome: Unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string UnknownName = "Unknown";

    /// <summary>Gives the Control line of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: One line of the tooltip.</para>
    /// <para>When to use: For a hex of the strategic map.</para>
    /// <para>Expected outcome: A labeled line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The tooltip's context.</param>
    /// <param name="cell">The hex.</param>
    public static ImmutableArray<TipRun> Line(HexTooltipContext context, HexCell cell) =>
        HexTooltipLine.Labeled("Control", Label(context, cell));

    /// <summary>Gives the words of the Control line.</summary>
    /// <remarks>
    /// <para>Purpose: A home hex always names its homes. Any other hex names its controller only while the viewer sees it, as in the reference, so a hex out of sight reads Unknown also when its last known controller is in the view.</para>
    /// <para>When to use: By <see cref="Line"/> and by tests.</para>
    /// <para>Expected outcome: For example Human (home), W. Turkey (Human &amp; W. Turkey homes), or Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The tooltip's context.</param>
    /// <param name="cell">The hex.</param>
    public static string Label(HexTooltipContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        MatchState state = context.State;
        bool held = state.Control.TryGetValue(cell, out Owner controller);
        ImmutableArray<MatchSeat> homes = [.. state.Seats.Where(seat => seat.Home.Hexes.Contains(cell))];
        if (homes.IsEmpty && !context.IsVisible(cell))
        {
            return UnknownName;
        }

        string controllerName = held ? NameOf(context, controller) : SideNames.NeutralName;
        if (homes.IsEmpty)
        {
            return controllerName;
        }

        if (homes.Length >= 2)
        {
            return $"{controllerName} ({string.Join(" & ", homes.Select(seat => SideNames.Of(context.Map, seat)))} homes)";
        }

        MatchSeat home = homes[0];
        return held && controller.Seat == home.Id
            ? $"{SideNames.Of(context.Map, home)} (home)"
            : $"{controllerName} ({SideNames.Of(context.Map, home)} home)";
    }

    /// <summary>Names an owner.</summary>
    /// <remarks>
    /// <para>Purpose: Gives Neutral its fixed name and a seat its side name.</para>
    /// <para>When to use: By the tip text.</para>
    /// <para>Expected outcome: The name of the owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The context of the tip.</param>
    /// <param name="owner">The owner.</param>
    private static string NameOf(HexTooltipContext context, Owner owner)
    {
        if (owner.Seat is not { } seat)
        {
            return SideNames.NeutralName;
        }

        MatchSeat? found = context.State.Seats.FirstOrDefault(candidate => candidate.Id == seat);
        return found is null ? seat.ToString() : SideNames.Of(context.Map, found);
    }
}
