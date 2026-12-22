namespace AgentWars.Presentation.Players;

/// <summary>What the client draws from a <see cref="PlayersFeed"/>.</summary>
/// <remarks>
/// <para>Purpose: The tab, the drop question that is open for this client, and the kind of leave question.</para>
/// <para>When to use: Built by <see cref="PlayersFeedModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Tab">The Players tab.</param>
/// <param name="Drop">The drop dialog, or null while no question is open for this client.</param>
/// <param name="DropSeat">The seat that the drop question is about, or null.</param>
/// <param name="Leave">Which leave and quit questions to ask.</param>
public sealed record PlayersFeedView(PlayersTabView Tab, DropDialogView? Drop, int? DropSeat, LeaveKind Leave);
