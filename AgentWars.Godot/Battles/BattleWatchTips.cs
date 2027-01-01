using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>Gives the hover tip of a battle that the client only watches.</summary>
/// <remarks>
/// <para>Purpose: An observer's battle has no order input, so no pointer and no tip. This source tracks the pointer on its own and describes the hex as a party's tip does, with no order lines and no clicks.</para>
/// <para>When to use: One for a battle's scene that the client watches, handed to the theater while the battle is on screen.</para>
/// <para>Expected outcome: The facts of the hex under the pointer, and no tip while a popup is open or the pointer is off the ground.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="map">The battle's scene.</param>
/// <param name="gameMap">The map of the match, for the flags.</param>
/// <param name="popupOpen">Whether a popup is open.</param>
internal sealed class BattleWatchTips(BattleMap map, GameMap gameMap, Func<bool> popupOpen) : IHexTipSource
{
    private readonly MapHover _hover = map.MakeHover();

    private FlagAtlas? _atlas;

    private int _version;

    private BattlePlanning? _planning;

    /// <summary>Gives the identity and birth facts of a sub-unit's parent, for the Bonuses of a single sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The hex tip of a cell with one sub-unit lists its Bonuses.</para>
    /// <para>When to use: Set each time a view is shown.</para>
    /// <para>Expected outcome: Null leaves the Bonuses out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<SubUnit, (UnitIdentity? Identity, BirthFacts? Birth)>? IdentityOf { get; set; }

    /// <summary>Gets or sets whether a beat plays back.</summary>
    /// <remarks>
    /// <para>Purpose: The unit's tip on a piece waits for the beat to end, as on the world map.</para>
    /// <para>When to use: Set by the wiring each frame.</para>
    /// <para>Expected outcome: While true the pointer on a piece gets the hex's tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Playing { get; set; }

    /// <summary>Gives the tip the battle as the latest view shows it.</summary>
    /// <remarks>
    /// <para>Purpose: The facts of a hex come from the battle as the rules see it.</para>
    /// <para>When to use: Each time a battle view is shown.</para>
    /// <para>Expected outcome: An open tip redraws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="planning">The battle built from the view.</param>
    public void Show(BattlePlanning planning)
    {
        _planning = planning;
        _version++;
    }

    /// <summary>A number that changes when the tip of the same hex would read differently.</summary>
    /// <remarks>
    /// <para>Purpose: The tooltip layer redraws an open tip when the view changes.</para>
    /// <para>When to use: Read by the tooltip layer each frame.</para>
    /// <para>Expected outcome: A new number after each view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Version => _version;

    /// <summary>Whether the tip on screen is a transient one.</summary>
    /// <remarks>
    /// <para>Purpose: A watched battle gives no refusals.</para>
    /// <para>When to use: Read after <see cref="Describe"/>.</para>
    /// <para>Expected outcome: Always false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Transient => false;

    /// <summary>The flags that the tip's text draws.</summary>
    /// <remarks>
    /// <para>Purpose: Made once for the map.</para>
    /// <para>When to use: Read by the tooltip layer.</para>
    /// <para>Expected outcome: The atlas of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public FlagAtlas? Flags => _atlas ??= FlagAtlas.For(gameMap);

    /// <summary>Gives the hex under the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: Names what the tooltip layer should describe.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A target that describes the hex, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexTipTarget? Candidate()
    {
        _hover.Update(map.GetViewport(), _planning is not null && !popupOpen() && !Input.IsMouseButtonPressed(MouseButton.Left));
        // The pointer on a lone unit's coin shows that unit's own tip, as on the world map.
        if (!Playing && _planning is { } planning && _hover.Piece is { } cell && map.Board?.PileAt(cell) is { Units.Length: 1 } pile && BattleHexTooltip.HasUnitTip(planning, cell, IdentityOf))
        {
            return new HexTipTarget(cell, false, pile.Units[0].Id);
        }

        return _hover.Hex is { } hex ? new HexTipTarget(hex, false) : null;
    }

    /// <summary>Writes the tip of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The hex's facts.</para>
    /// <para>When to use: When the target changed.</para>
    /// <para>Expected outcome: The text, or null for a hex outside the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="target">The target.</param>
    public TipText? Describe(HexTipTarget target)
    {
        if (_planning is not { } planning)
        {
            return null;
        }

        return target.Unit is { } standIn ? BattleHexTooltip.SubUnitTip(planning, standIn, IdentityOf) : BattleHexTooltip.Build(planning, target.Cell, IdentityOf);
    }
}
