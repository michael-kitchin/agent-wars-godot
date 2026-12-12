using Godot;
using HexToy.Logic;

namespace HexToy.Client;

/// <summary>Root node of the toy scene.</summary>
/// <remarks>
/// <para>Purpose: Owns the toy's startup and, later, its current state.</para>
/// <para>When to use: It is the script on <c>Main.tscn</c>; the engine creates it.</para>
/// <para>Expected outcome: Logs readiness as the last step of startup.</para>
/// </remarks>
public sealed partial class Main : Node3D
{
    /// <summary>Radius of the board, in hexes from the center.</summary>
    private const int BoardRadius = 3;

    /// <summary>Center-to-corner size of one hex, in world units.</summary>
    private const double HexSize = 1.0;

    /// <summary>How long the survey works on each hex, so a full survey takes about four seconds.</summary>
    private static readonly TimeSpan SurveyWorkPerHex = TimeSpan.FromMilliseconds(100);

    /// <summary>Layout shared by drawing and picking.</summary>
    private readonly HexLayout _layout = new(HexSize);

    /// <summary>The current state; only <see cref="ApplyState"/> replaces it.</summary>
    private BoardState _state = null!;

    public override void _Ready()
    {
        var board = HexBoard.CreateHexagon(BoardRadius);
        GetNode<HexBoardView>("HexBoardView").Build(board, _layout);
        _state = BoardState.Create(board, new HexCoordinate(0, 0));
        ApplyState(_state);

        double extent = board.Hexes.Max(hex =>
        {
            PlanePoint center = _layout.CenterOf(hex);
            return Math.Sqrt((center.X * center.X) + (center.Z * center.Z));
        });
        GetNode<CameraRig>("CameraRig").SetBounds(extent);

        var runner = GetNode<SurveyRunner>("SurveyRunner");
        var statusPanel = GetNode<StatusPanel>("Interface/StatusPanel");
        runner.Configure(board, SurveyWorkPerHex);
        runner.StatusChanged += statusPanel.ShowSurvey;
        statusPanel.SurveyToggled += runner.Toggle;

        var session = GetNode<PeerSession>("PeerSession");
        session.StatusChanged += statusPanel.ShowPeer;
        session.Start(ReadLaunchOptions(statusPanel));

        // Keep this call last: the load check waits for this line.
        ToyLog.Info("HexToy ready");
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true } click)
        {
            return;
        }

        if (click.ButtonIndex == MouseButton.Left)
        {
            ApplyState(_state.Select(HexUnder(click.Position)));
        }
        else if (click.ButtonIndex == MouseButton.Right && HexUnder(click.Position) is { } target)
        {
            ApplyState(_state.MoveToken(target));
        }
    }

    /// <summary>Reads the launch options from the arguments after <c>--</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a typo from stopping the toy: a bad argument is logged and shown, and the copy plays alone.</para>
    /// <para>When to use: Once at startup.</para>
    /// <para>Expected outcome: The parsed options, or solo options after a bad argument.</para>
    /// </remarks>
    private static LaunchOptions ReadLaunchOptions(StatusPanel statusPanel)
    {
        try
        {
            return LaunchOptions.Parse(OS.GetCmdlineUserArgs());
        }
        catch (ArgumentException exception)
        {
            ToyLog.Error("Bad launch argument", exception);
            statusPanel.ShowPeer(exception.Message);
            return new LaunchOptions(PeerRole.Solo, LaunchOptions.DefaultPort);
        }
    }

    /// <summary>Finds the hex under a screen position.</summary>
    /// <remarks>
    /// <para>Purpose: Chains the camera's ray pick and the layout's inverse into one lookup.</para>
    /// <para>When to use: On a mouse click.</para>
    /// <para>Expected outcome: The hex, which may be off the board, or null when the ray misses the plane.</para>
    /// </remarks>
    private HexCoordinate? HexUnder(Vector2 screenPosition) =>
        GetNode<CameraRig>("CameraRig").PickPlane(screenPosition) is { } point ? _layout.HexAt(point) : null;

    /// <summary>Makes a state current and shows it everywhere.</summary>
    /// <remarks>
    /// <para>Purpose: The one path from input, through state, to the display.</para>
    /// <para>When to use: At startup and after every input that may change the state.</para>
    /// <para>Expected outcome: The board view and the side panel show the state.</para>
    /// </remarks>
    private void ApplyState(BoardState state)
    {
        _state = state;
        GetNode<HexBoardView>("HexBoardView").ShowState(state);
        GetNode<SelectionPanel>("Interface/SelectionPanel").ShowState(state);
    }
}
