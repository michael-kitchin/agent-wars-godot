using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shots of damage and weather attrition: cracked pieces, stack lists with their marks, a damaged unit's tip, a hex tip in snow and the update of a turn that damaged, repaired and wore units.</summary>
/// <remarks>
/// <para>Purpose: Opens the saved winter match that <c>SampleServiceMatchTests</c> in the host tests writes, finds its placed units by the ordinals of their IDs, never by a fixed cell, and drives the camera, the clicks, the hover and Ready through the calls that a player's input makes.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots, in a match that was loaded from a file.</para>
/// <para>Expected outcome: <see cref="TryStage"/> returns true once the state stands. A file without the units leaves the shot unstaged, and the director then names it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class DamageDocShots : IDocShotScene
{
    // The ordinals that the sample match gives its placed units, in AgentWars.Host.Tests/Sessions/SampleServiceMatchTests.cs.
    private const int RowWhole = 21;
    private const int RowOneLost = 22;
    private const int RowTwoLost = 23;
    private const int StackWhole = 24;
    private const int SnowGreen = 31;

    private const int SettleFrames = 90;
    private const int HoverFrames = 60;
    private const float SideMargin = 120f;
    private const float CoinHeight = 140f;
    private const float FootMargin = 60f;
    private const int SnowSearchRings = 6;
    private static readonly Vector2 Parked = new(30f, 500f);

    private readonly DocShot _shot;
    private int _step;
    private int _wait;
    private HexCell[] _cells = [];
    private bool _readyPressed;

    /// <summary>Makes the staging for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which shot to stage.</para>
    /// <para>When to use: Once, by <see cref="DocShotScenes"/>.</para>
    /// <para>Expected outcome: A scene that has staged nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public DamageDocShots(DocShot shot)
    {
        _shot = shot;
    }

    /// <inheritdoc />
    public int FrameLimit => 3600;

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => MapOf(tree) is { Board: not null } && DocShotParts.Shown<Control>(tree, "Console") is not null;

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        if (!_readyPressed)
        {
            // The toast that names the loaded file is no part of any picture, and the turn's own toast comes after Ready.
            foreach (MapToast toast in tree.Root.FindChildren("*", string.Empty, true, false).OfType<MapToast>())
            {
                toast.Visible = false;
            }
        }

        if (_wait > 0)
        {
            _wait--;
            return false;
        }

        MatchMap map = MapOf(tree)!;
        if (_step == 0)
        {
            return Choose(tree, map);
        }

        return _shot switch
        {
            DocShot.DamageMapPieces => true,
            DocShot.DamageReport => StageReport(tree),
            DocShot.WeatherAttritionHexTip => StageHover(tree, map.ScreenOf(_cells[0])),
            _ => StageCallout(tree, map),
        };
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) => _shot switch
    {
        DocShot.DamageMapPieces => PiecesBox(tree),
        DocShot.DamageStackList or DocShot.WeatherAttritionStackList => DocShotParts.RectOf(Callout(tree)),
        DocShot.DamageReport => DocShotParts.RectOf(Toast(tree)),
        _ => DocShotParts.RectOf(Tip(tree)),
    };

    private static MatchMap? MapOf(SceneTree tree) => tree.Root.FindChildren("Match", string.Empty, true, false).OfType<MatchMap>().FirstOrDefault();

    // A refreshed callout is named by the engine after the one that it replaces, so it is found by its type.
    private static StackCallout? Callout(SceneTree tree) =>
        tree.Root.FindChildren("*", string.Empty, true, false).OfType<StackCallout>().FirstOrDefault(callout => callout.IsVisibleInTree() && !callout.IsQueuedForDeletion());

    private static MapToast? Toast(SceneTree tree) =>
        tree.Root.FindChildren("*", string.Empty, true, false).OfType<MapToast>().FirstOrDefault(toast => toast.IsVisibleInTree());

    private static PanelContainer? Tip(SceneTree tree) => DocShotParts.Shown<PanelContainer>(tree, "Tip");

    private bool Next(int wait)
    {
        _step++;
        _wait = wait;
        return false;
    }

    // The hex of the seat's own unit of an ordinal.
    private static HexCell? CellOf(MapBoard board, int ordinal) =>
        board.Piles.FirstOrDefault(pile => pile.Units.Any(unit => unit.Id.Ordinal == ordinal && unit.Owner.Seat == board.Viewer))?.Cell;

    // Finds the hexes of the shot and aims the camera at them.
    private bool Choose(SceneTree tree, MatchMap map)
    {
        // The report needs the Command tab's Start, and the other shots need the map clear of the console.
        if (_shot != DocShot.DamageReport)
        {
            DocShotParts.FoldConsole(tree);
        }

        MapBoard board = map.Board!;
        HexCell?[] found = _shot switch
        {
            DocShot.DamageMapPieces => [CellOf(board, RowWhole), CellOf(board, RowOneLost), CellOf(board, RowTwoLost)],
            DocShot.DamageStackList or DocShot.DamageUnitTip => [CellOf(board, StackWhole)],
            DocShot.WeatherAttritionStackList => [CellOf(board, SnowGreen)],
            DocShot.WeatherAttritionHexTip => [EmptySnow(map, CellOf(board, SnowGreen))],
            _ => [],
        };
        if (found.Any(cell => cell is null))
        {
            return false;
        }

        _cells = [.. found.Select(cell => cell!.Value)];
        GameLog.Info("Doc shot: the hexes of {0} are {1}", AgentWars.Presentation.Map.DocShots.Name(_shot), string.Join(", ", _cells));
        if (_shot == DocShot.DamageMapPieces)
        {
            map.FrameCells([.. _cells]);
        }
        else if (_cells.Length > 0)
        {
            map.FocusOn(_cells[0]);
        }

        return Next(SettleFrames);
    }

    // The empty explored land hex in snow nearest the snow stack, that is no large city, which would shelter units, and no neutral land. The sample match makes sure that there is one.
    private static HexCell? EmptySnow(MatchMap map, HexCell? near)
    {
        if (near is not { } center)
        {
            return null;
        }

        MapBoard board = map.Board!;
        return Enumerable.Range(1, SnowSearchRings)
            .SelectMany(ring => HexGrid.Disk(center, ring).Except(HexGrid.Disk(center, ring - 1)).Order())
            .Cast<HexCell?>()
            .FirstOrDefault(cell => board.Map.Hexes.TryGetValue(cell!.Value, out StrategicHex? row) && row.Terrain != TerrainKind.Water && row.Role != HexRole.NeutralBorder
                && row.Infrastructure.UrbanCells < board.Map.Profile.Rules.NavalMinUrbanCells && board.PileAt(cell.Value) is null && board.IsExplored(cell.Value)
                && map.Inspection.WeatherOf(cell.Value) == WeatherState.Snow);
    }

    // Clicks the stack's piece, which opens its list, and for the tip rests the pointer on the flag of the unit that has lost one step.
    private bool StageCallout(SceneTree tree, MatchMap map)
    {
        if (_step == 1)
        {
            if (map.PieceMiddleOf(_cells[0]) is not { } point)
            {
                return false;
            }

            DocShotParts.Click(tree.Root, point);
            return Next(SettleFrames / 3);
        }

        if (_step == 2)
        {
            if (Callout(tree) is null)
            {
                return false;
            }

            // The pointer leaves the piece, so that no tip of the piece covers the list.
            DocShotParts.MoveMouse(tree.Root, Parked);
            return Next(SettleFrames / 3);
        }

        if (_shot != DocShot.DamageUnitTip)
        {
            return _step >= 3 && Callout(tree) is not null;
        }

        if (_step == 3)
        {
            if (DamagedFlag(tree) is not { } flag)
            {
                return false;
            }

            DocShotParts.MoveMouse(tree.Root, flag.GetGlobalRect().GetCenter());
            return Next(HoverFrames);
        }

        return Tip(tree) is not null;
    }

    // The origin flag of the callout's row whose mark is one yellow cross.
    private static OriginFlag? DamagedFlag(SceneTree tree)
    {
        Texture2D? cross = TipPictures.Of(TipIcon.YellowCross);
        return Callout(tree)?.FindChildren("*", "HBoxContainer", true, false).OfType<HBoxContainer>()
            .FirstOrDefault(row => row.GetChildren().OfType<TextureRect>().Any(mark => mark.Name == "Damage" && mark.Texture == cross))?
            .GetChildren().OfType<OriginFlag>().FirstOrDefault();
    }

    // Rests the pointer on a point of an empty hex until its tip opens.
    private bool StageHover(SceneTree tree, Vector2? at)
    {
        if (_step == 1)
        {
            if (at is not { } point)
            {
                return false;
            }

            DocShotParts.MoveMouse(tree.Root, point);
            return Next(HoverFrames);
        }

        return Tip(tree) is not null;
    }

    // Starts the commanders, presses Ready as a player does, and waits for the turn's update.
    private bool StageReport(SceneTree tree)
    {
        if (_step == 1)
        {
            // A saved match that is opened again waits for Start on the Command tab.
            if (DocShotParts.Shown<Button>(tree, "PlanningToggle") is { Text: "Start" } start)
            {
                DocShotParts.Press(start);
                return Next(SettleFrames / 3);
            }

            return Next(0);
        }

        if (_step == 2)
        {
            // A question that asks whether to start with the built-in commander is answered with its own Start.
            Button? confirm = tree.Root.FindChildren("*", "Button", true, false).OfType<Button>()
                .FirstOrDefault(button => button.Text == "Start" && button.Name != "PlanningToggle" && button.IsVisibleInTree());
            if (confirm is not null)
            {
                DocShotParts.Press(confirm);
                return Next(SettleFrames / 3);
            }

            ReadyButton? ready = tree.Root.FindChildren("Ready", string.Empty, true, false).OfType<ReadyButton>()
                .Where(button => button.IsVisibleInTree() && !button.Disabled).OrderByDescending(button => button.Size.X).FirstOrDefault();
            if (ready is null)
            {
                return false;
            }

            _readyPressed = true;
            DocShotParts.Press(ready);
            return Next(SettleFrames);
        }

        // The toast shows when the turn's playback is done, and it is taken once it has settled.
        if (_step == 3)
        {
            return Toast(tree) is not null && Next(SettleFrames);
        }

        return Toast(tree) is not null;
    }

    // The three hexes with their coins, and a margin.
    private Rect2I? PiecesBox(SceneTree tree)
    {
        MatchMap? map = MapOf(tree);
        if (map is null || _cells.Length == 0)
        {
            return null;
        }

        Vector2?[] points = [.. _cells.Select(map.ScreenOf)];
        if (points.Any(point => point is null))
        {
            return null;
        }

        Rect2 box = new(points[0]!.Value, Vector2.Zero);
        foreach (Vector2? point in points.Skip(1))
        {
            box = box.Expand(point!.Value);
        }

        box = box.GrowIndividual(SideMargin, CoinHeight, SideMargin, FootMargin).Intersection(new Rect2(Vector2.Zero, tree.Root.GetVisibleRect().Size));
        return new Rect2I((int)box.Position.X, (int)box.Position.Y, (int)box.Size.X, (int)box.Size.Y);
    }
}
