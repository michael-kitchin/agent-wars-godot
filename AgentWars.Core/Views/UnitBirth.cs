using AgentWars.Core.Geometry;
using AgentWars.Core.Service;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Views;

/// <summary>Where and when a unit was born, as a human player may read it.</summary>
/// <remarks>
/// <para>Purpose: Electron's Bonuses tooltip is the same for every unit on the map, so a player reads an enemy's formation date, hired state and birth bonuses. The host works these facts out, because a client cannot: it may not know the cities that decide the tech tier.</para>
/// <para>When to use: Sent beside a view to a human client or an observer, never inside <see cref="MatchView"/>. No AI side may get one, because a briefing or a tool result must not change.</para>
/// <para>Expected outcome: An immutable value for a unit in the view, or for a casualty that the seat's last turn report names.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="Cell">The strategic hex it was born in.</param>
/// <param name="Terrain">The terrain of its birth hex.</param>
/// <param name="Place">The text of its birth place, as the reference writes the Origin row, or null.</param>
/// <param name="FormedTurn">The turn it was formed.</param>
public sealed record UnitBirth(UnitId Unit, HexCell Cell, TerrainKind Terrain, string? Place, int FormedTurn)
{
    /// <summary>What the unit has done, when the viewer may read it.</summary>
    /// <remarks>
    /// <para>Purpose: The Service section of the unit tip.</para>
    /// <para>When to use: Read it for the tooltip.</para>
    /// <para>Expected outcome: The record for the viewer's own unit, for every unit seen by an observer and for every unit after the match ends, or null. A missile and a destroyed unit have none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ServiceRecord? Service { get; init; }

    /// <summary>The flag code of the unit's birth area.</summary>
    /// <remarks>
    /// <para>Purpose: The flag before the unit's name and the Origin row.</para>
    /// <para>When to use: Read it for the tooltip.</para>
    /// <para>Expected outcome: The subdivision code, else the country code, else null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? OriginCode { get; init; }

    /// <summary>Whether the unit is a mercenary.</summary>
    /// <remarks>
    /// <para>Purpose: The Mercenary row of the tooltip.</para>
    /// <para>When to use: Read it for any unit.</para>
    /// <para>Expected outcome: True for a hired unit, also another side's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsMercenary { get; init; }

    /// <summary>Whether the unit is Neutral and may be hired again by the viewer.</summary>
    /// <remarks>
    /// <para>Purpose: The Mercenary row reads "For Hire" for such a unit.</para>
    /// <para>When to use: Read it for a Neutral unit.</para>
    /// <para>Expected outcome: True for a hireable Neutral unit that is not aboard, carries nothing and stands on no hex that another side fortified, as the reference's <c>neutralUnitOfferedForRehire</c> says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ForHire { get; init; }

    /// <summary>Whether the unit's birth hex gives the advanced tech tier.</summary>
    /// <remarks>
    /// <para>Purpose: The Tech row and the upkeep of a mercenary.</para>
    /// <para>When to use: Read it when the tech bonus is on.</para>
    /// <para>Expected outcome: The tier the core works out from the birth hex, whatever the bonus setting says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Advanced { get; init; }
}
