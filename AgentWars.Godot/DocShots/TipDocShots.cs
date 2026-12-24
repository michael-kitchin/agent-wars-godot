using AgentWars.Core.Logging;
using AgentWars.Core.Units;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Selection;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shots of the Bonuses tip that a unit's origin flag shows.</summary>
/// <remarks>
/// <para>Purpose: Picks one of the seat's own units of the wanted type from its board, selects it as a click does, unfolds the selection panel, and rests the pointer on the flag of the unit's row until the tip opens, as a player does.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots, in a match that was just started.</para>
/// <para>Expected outcome: <see cref="TryStage"/> returns true once the tip shows. The picture is cropped to the tip.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TipDocShots : IDocShotScene
{
    private const int SettleFrames = 90;

    private readonly DocShot _shot;
    private int _step;
    private int _wait;
    private UnitPile? _pile;

    /// <summary>Makes the staging for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which shot to stage.</para>
    /// <para>When to use: Once, by <see cref="DocShotScenes"/>.</para>
    /// <para>Expected outcome: A scene that has staged nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public TipDocShots(DocShot shot)
    {
        _shot = shot;
    }

    /// <inheritdoc />
    public int FrameLimit => 2400;

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => MapOf(tree) is { Board: not null };

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        if (_wait > 0)
        {
            _wait--;
            return false;
        }

        MatchMap map = MapOf(tree)!;
        UnitType type = _shot == DocShot.UnitBonusesArmored ? UnitType.Armor : UnitType.Infantry;
        switch (_step)
        {
            case 0:
                MapBoard board = map.Board!;
                _pile = board.Piles.FirstOrDefault(pile => pile.Units.Any(unit => unit.Owner.Seat == board.Viewer && unit.Type == type && unit.Carrier is null));
                if (_pile is null)
                {
                    return false;
                }

                GameLog.Info("Doc shot: the {0} stands on {1}", type, _pile.Cell);
                map.FocusOn(_pile.Cell);
                _step = 1;
                _wait = SettleFrames;
                return false;
            case 1:
                BoardUnit unit = _pile!.Units.First(candidate => candidate.Type == type && candidate.Carrier is null && candidate.Owner.Seat == map.Board!.Viewer);
                map.Input.Select(UnitSelection.Of([unit.Id]));
                _step = 2;
                _wait = 30;
                return false;
            case 2:
                if (DocShotParts.Shown<Control>(tree, "SelectionPanel")?.FindChild("Expand", true, false) is Button expand)
                {
                    DocShotParts.Press(expand);
                    _step = 3;
                    _wait = 30;
                }

                return false;
            case 3:
                if (Flag(tree) is { } flag)
                {
                    DocShotParts.MoveMouse(tree.Root, flag.GetGlobalRect().GetCenter());
                    _step = 4;
                }

                return false;
            default:
                return Tip(tree) is not null;
        }
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) => DocShotParts.RectOf(Tip(tree));

    private static MatchMap? MapOf(SceneTree tree) => tree.Root.FindChildren("Match", string.Empty, true, false).OfType<MatchMap>().FirstOrDefault();

    private static OriginFlag? Flag(SceneTree tree) =>
        DocShotParts.Shown<Control>(tree, "SelectionPanel")?.FindChildren("*", "TextureRect", true, false).OfType<OriginFlag>().FirstOrDefault(flag => flag.IsVisibleInTree());

    private static PanelContainer? Tip(SceneTree tree) => DocShotParts.Shown<PanelContainer>(tree, "Tip");
}
