using System.Collections.Immutable;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Lobby;

/// <summary>Lists the home regions that a seat of a shared lobby may pick.</summary>
/// <remarks>
/// <para>Purpose: A home that another seat holds is shown with that seat's player and cannot be picked, as the new-game screen does for its own rows. The host still checks every pick, so this only keeps a player from asking for a home that is known to be taken.</para>
/// <para>When to use: When the home list of a row of the multiplayer lobby is built.</para>
/// <para>Expected outcome: One choice for each home of the map, in the map's order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LobbyHomeChoices
{
    /// <summary>Lists the choices of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Marks each home that another seat holds with that seat's player.</para>
    /// <para>When to use: For a row whose <see cref="LobbySeatControls.CanPickHome"/> is set.</para>
    /// <para>Expected outcome: A home that this seat holds itself is free. A home with no holder in the lobby is free.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The lobby, with each seat's home.</param>
    /// <param name="view">The rows that were built from it.</param>
    /// <param name="seat">The number of the seat that picks.</param>
    /// <param name="homes">The homes of the lobby's map.</param>
    public static ImmutableArray<HomeChoice> For(LobbyInput input, HostLobbyView view, int seat, ImmutableArray<HomeSummary> homes)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(view);
        return
        [
            .. homes.Select(home =>
            {
                LobbySeatInput? holder = input.Seats.FirstOrDefault(other => other.Number != seat && other.Kind != LobbySeatKindInput.Closed && string.Equals(other.HomeId, home.Id, StringComparison.Ordinal));
                string? who = holder is null ? null : view.Rows.FirstOrDefault(row => row.Number == holder.Number)?.Player ?? "Seat " + holder.Number;
                return new HomeChoice(home, who);
            }),
        ];
    }
}
