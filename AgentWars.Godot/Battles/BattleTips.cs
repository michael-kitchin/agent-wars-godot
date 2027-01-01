using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>Gives the hex tooltip of a battle that the player fights.</summary>
/// <remarks>
/// <para>Purpose: Like <see cref="HexTips"/> for the world map: the hex's facts, or what an order on it would do, with the odds of a shot. The hovered hex and the selection come from the battle's own input, and the facts from the battle as the rules see it.</para>
/// <para>When to use: One for a battle's scene, handed to the theater, which puts it in the tooltip layer and puts the world's back when the battle closes.</para>
/// <para>Expected outcome: No tip while the pointer is outside the battle's footprint, a popup is open or the left button is down.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="map">The battle's scene.</param>
/// <param name="theater">Says which battle is on screen.</param>
/// <param name="gameMap">The map of the match, for the flags.</param>
/// <param name="sideName">Names the side of an owner.</param>
/// <param name="strikeTarget">Reads what an air strike aims at.</param>
/// <param name="popupOpen">Whether a popup is open.</param>
internal sealed class BattleTips(BattleMap map, PlayTheater theater, GameMap gameMap, Func<Owner, string> sideName, Func<StrikeTarget> strikeTarget, Func<bool> popupOpen) : IHexTipSource
{
    private FlagAtlas? _atlas;

    private int _version;

    private (object? Planning, object? Drafts, AimMode Aim, StrikeTarget Strike, int Selected) _last;

    private bool _transient;

    /// <summary>Gives the identity and birth facts of a sub-unit's parent, for the Bonuses of a single sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The hex tip of a cell with one sub-unit lists its Bonuses, as the world map's coin tip does.</para>
    /// <para>When to use: Set each time a view is shown, because the birth records come with the view.</para>
    /// <para>Expected outcome: Null leaves the Bonuses out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<SubUnit, (UnitIdentity? Identity, BirthFacts? Birth)>? IdentityOf { get; set; }

    /// <summary>A number that changes when the tip of the same hex would read differently.</summary>
    /// <remarks>
    /// <para>Purpose: The tooltip layer redraws an open tip when the drafts, the view, the aim or the selection change.</para>
    /// <para>When to use: Read by the tooltip layer each frame.</para>
    /// <para>Expected outcome: A new number after such a change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Version
    {
        get
        {
            BattleFace? face = theater.Battle;
            (object?, object?, AimMode, StrikeTarget, int) now = (Past ?? face?.Planning, face?.Drafts, theater.Aim, strikeTarget(), theater.Selection.Units.IsDefault ? 0 : theater.Selection.Units.Length);
            if (now != _last)
            {
                _last = now;
                _version++;
            }

            return _version;
        }
    }

    /// <summary>Whether the tip on screen is a transient one.</summary>
    /// <remarks>
    /// <para>Purpose: A refusal's tip fades by itself.</para>
    /// <para>When to use: Read after <see cref="Describe"/>.</para>
    /// <para>Expected outcome: True for a transient order tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Transient => _transient;

    /// <summary>Gets or sets whether a beat plays back.</summary>
    /// <remarks>
    /// <para>Purpose: The unit's tip on a piece waits for the beat to end, as on the world map.</para>
    /// <para>When to use: Set by the wiring each frame.</para>
    /// <para>Expected outcome: While true the pointer on a piece gets the hex's tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Playing { get; set; }

    /// <summary>Gets or sets the past beat that the replay of the beats shows.</summary>
    /// <remarks>
    /// <para>Purpose: A tip describes the units on screen, which during a replay are a past beat's.</para>
    /// <para>When to use: Set by the wiring when a past beat is drawn, and cleared when the replay is left.</para>
    /// <para>Expected outcome: Null for the live beat. While set, the tips read it and no order tip shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattlePlanning? Past { get; set; }

    /// <summary>The flags that the tip's text draws.</summary>
    /// <remarks>
    /// <para>Purpose: Made once for the map.</para>
    /// <para>When to use: Read by the tooltip layer.</para>
    /// <para>Expected outcome: The atlas of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public FlagAtlas? Flags => _atlas ??= FlagAtlas.Load(gameMap);

    /// <summary>Gives the hex under the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: Names what the tooltip layer should describe.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A target, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexTipTarget? Candidate()
    {
        if (theater.Battle is not { } face || map.Input is not { Enabled: true } input || Input.IsMouseButtonPressed(MouseButton.Left) || popupOpen() || input.PointerHex is not { } hex)
        {
            return null;
        }

        bool ordering = !face.Playing && Past is null && !theater.Selection.IsEmpty && !Input.IsKeyPressed(Key.Shift);

        // The pointer on a lone unit's coin shows that unit's own tip and no order tip, except while a beat plays back, as on the world map.
        if (!Playing && input.LonePiece is { } lone && BattleHexTooltip.HasUnitTip(Past ?? face.Planning, lone.Cell, IdentityOf))
        {
            return new HexTipTarget(lone.Cell, false, lone.Unit);
        }

        return new HexTipTarget(hex, ordering);
    }

    /// <summary>Writes the tip of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The hex's facts, or what the order in hand would do there.</para>
    /// <para>When to use: When the target changed.</para>
    /// <para>Expected outcome: The text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="target">The target.</param>
    public TipText? Describe(HexTipTarget target)
    {
        _transient = false;
        if (theater.Battle is not { } face)
        {
            return null;
        }

        BattlePlanning planning = Past ?? face.Planning;
        if (target.Unit is { } standIn)
        {
            return BattleHexTooltip.SubUnitTip(planning, standIn, IdentityOf);
        }

        if (!target.Ordering)
        {
            return BattleHexTooltip.Build(planning, target.Cell, IdentityOf);
        }

        OrderTip? tip = BattleOrderTips.Build(face.Planning, face.Drafts, new PlanRequest { Selection = theater.Selection.Units, Target = target.Cell, Mode = theater.Aim, StrikeTarget = strikeTarget() }, sideName);
        _transient = tip?.Transient ?? false;
        return tip?.Text;
    }
}
