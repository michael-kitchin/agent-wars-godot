using AgentWars.Core.Logging;
using AgentWars.Core.Units;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Selection;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shots of the tip that a unit's origin flag shows, with its bonuses or its service record.</summary>
/// <remarks>
/// <para>Purpose: Picks one of the seat's own units from its board, of the wanted type or, for a service record, by the ordinal that the sample match gives it, selects it as a click does, unfolds the selection panel, and rests the pointer on the flag of the unit's row until the tip opens, as a player does.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots, in a match that was just started, or for a service record in the saved match that <c>SampleServiceMatchTests</c> in the host tests writes.</para>
/// <para>Expected outcome: <see cref="TryStage"/> returns true once the tip shows. The picture is cropped to the tip.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TipDocShots : IDocShotScene
{
    private const int SettleFrames = 90;

    // The ordinals of the units with service records in AgentWars.Host.Tests/Sessions/SampleServiceMatchTests.cs.
    private const int OldGuardArmor = 12;
    private const int VeteranAir = 7;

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

        // The toast that names a loaded file is no part of the picture.
        foreach (MapToast toast in tree.Root.FindChildren("*", string.Empty, true, false).OfType<MapToast>())
        {
            toast.Visible = false;
        }

        MatchMap map = MapOf(tree)!;
        UnitType type = _shot switch
        {
            DocShot.UnitBonusesArmored or DocShot.ServiceOldGuardArmor => UnitType.Armor,
            DocShot.ServiceVeteranAir => UnitType.Air,
            _ => UnitType.Infantry,
        };
        switch (_step)
        {
            case 0:
                MapBoard board = map.Board!;
                _pile = board.Piles.FirstOrDefault(pile => pile.Units.Any(unit => Wanted(unit, board, type)));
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
                BoardUnit unit = _pile!.Units.First(candidate => Wanted(candidate, map.Board!, type));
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

    // The seat's own unit of the type that is not aboard, and for a service record the one of its ordinal.
    private bool Wanted(BoardUnit unit, MapBoard board, UnitType type)
    {
        int? ordinal = _shot switch
        {
            DocShot.ServiceOldGuardArmor => OldGuardArmor,
            DocShot.ServiceVeteranAir => VeteranAir,
            _ => null,
        };
        return unit.Owner.Seat == board.Viewer && unit.Type == type && unit.Carrier is null && (ordinal is null || unit.Id.Ordinal == ordinal);
    }

    private static MatchMap? MapOf(SceneTree tree) => tree.Root.FindChildren("Match", string.Empty, true, false).OfType<MatchMap>().FirstOrDefault();

    private static OriginFlag? Flag(SceneTree tree) =>
        DocShotParts.Shown<Control>(tree, "SelectionPanel")?.FindChildren("*", "TextureRect", true, false).OfType<OriginFlag>().FirstOrDefault(flag => flag.IsVisibleInTree());

    private static PanelContainer? Tip(SceneTree tree) => DocShotParts.Shown<PanelContainer>(tree, "Tip");
}
