using System.Collections.Immutable;

namespace AgentWars.Presentation.Players;

/// <summary>The Players tab, worded.</summary>
/// <remarks>
/// <para>Purpose: Everything the tab draws.</para>
/// <para>When to use: Built by <see cref="PlayersTabModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Note">The line under the title.</param>
/// <param name="Rows">The rows in seat order.</param>
/// <param name="Controls">The buttons of the host area, empty for a client without them.</param>
/// <param name="DoorNote">The sentence about a closed door, or null.</param>
public sealed record PlayersTabView(string Note, ImmutableArray<PlayersRowView> Rows, ImmutableArray<PlayersControl> Controls, string? DoorNote);
