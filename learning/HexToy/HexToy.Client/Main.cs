using Godot;
using HexToy.Logic;

namespace HexToy.Client;

/// <summary>Root node of the toy scene.</summary>
/// <remarks>
/// <para>Purpose: Connects the other nodes at startup, and owns the current state.</para>
/// <para>When to use: It is the script on <c>Main.tscn</c>; the engine creates it.</para>
/// <para>Expected outcome: Logs readiness as the last step of startup.</para>
/// </remarks>
public sealed partial class Main : Node3D
{
    /// <summary>Radius of the board, in hexes from the center.</summary>
    /// <remarks>
    /// <para>Purpose: Sets how large the toy's board is.</para>
    /// <para>When to use: Once at startup.</para>
    /// <para>Expected outcome: A board of 37 hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int BoardRadius = 3;

    /// <summary>Center-to-corner size of one hex, in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the scale of the board.</para>
    /// <para>When to use: When creating the layout.</para>
    /// <para>Expected outcome: Hexes that fit the camera's distances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double HexSize = 1.0;

    /// <summary>How long the survey works on each hex, so a full survey takes about four seconds.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the survey long enough to watch and to cancel.</para>
    /// <para>When to use: When configuring the survey runner.</para>
    /// <para>Expected outcome: 100 ms of work for each of 37 hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan SurveyWorkPerHex = TimeSpan.FromMilliseconds(100);

    /// <summary>Layout shared by drawing and picking.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a click land on the hex that is drawn there.</para>
    /// <para>When to use: When building the board and when picking.</para>
    /// <para>Expected outcome: One layout for the whole run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HexLayout _layout = new(HexSize);

    /// <summary>The current state; only <see cref="ApplyState"/> replaces it.</summary>
    /// <remarks>
    /// <para>Purpose: Is the one place the client keeps the state.</para>
    /// <para>When to use: Read it on input.</para>
    /// <para>Expected outcome: Set by the end of startup and never null after it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private BoardState _state = null!;

    /// <summary>The node that draws the board and the token.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a node lookup on every input.</para>
    /// <para>When to use: After <c>_Ready</c>, which sets it.</para>
    /// <para>Expected outcome: The scene's <c>HexBoardView</c> child.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HexBoardView _boardView = null!;

    /// <summary>The camera rig that turns clicks into plane points.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a node lookup on every click.</para>
    /// <para>When to use: After <c>_Ready</c>, which sets it.</para>
    /// <para>Expected outcome: The scene's <c>CameraRig</c> child.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CameraRig _cameraRig = null!;

    /// <summary>The panel that describes the selection.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a node lookup on every input.</para>
    /// <para>When to use: After <c>_Ready</c>, which sets it.</para>
    /// <para>Expected outcome: The scene's <c>Interface/SelectionPanel</c> node.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SelectionPanel _selectionPanel = null!;

    public override void _Ready()
    {
        _boardView = GetNode<HexBoardView>("HexBoardView");
        _cameraRig = GetNode<CameraRig>("CameraRig");
        _selectionPanel = GetNode<SelectionPanel>("Interface/SelectionPanel");

        var board = HexBoard.CreateHexagon(BoardRadius);
        _boardView.Build(board, _layout);
        _state = BoardState.Create(board, new HexCoordinate(0, 0));
        ApplyState(_state);

        double extent = board.Hexes.Max(hex =>
        {
            PlanePoint center = _layout.CenterOf(hex);
            return Math.Sqrt((center.X * center.X) + (center.Z * center.Z));
        });
        _cameraRig.SetBounds(extent);

        var runner = GetNode<SurveyRunner>("SurveyRunner");
        var statusPanel = GetNode<StatusPanel>("Interface/StatusPanel");
        runner.Configure(board, SurveyWorkPerHex);
        runner.StatusChanged += statusPanel.ShowSurvey;
        statusPanel.SurveyToggled += runner.Toggle;

        var session = GetNode<PeerSession>("PeerSession");
        session.StatusChanged += statusPanel.ShowPeer;
        LaunchOptions options = ReadLaunchOptions(out string? launchError);
        session.Start(options);
        if (launchError is not null)
        {
            // Shown after the session starts, because starting writes its own text to the same label.
            statusPanel.ShowPeer(launchError);
        }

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
    /// <para>Purpose: Keeps a typo from stopping the toy: a bad argument is logged and handed back for display, and the copy plays alone.</para>
    /// <para>When to use: Once at startup.</para>
    /// <para>Expected outcome: The parsed options and no error, or solo options and the error text after a bad argument.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static LaunchOptions ReadLaunchOptions(out string? launchError)
    {
        launchError = null;
        try
        {
            return LaunchOptions.Parse(OS.GetCmdlineUserArgs());
        }
        catch (ArgumentException exception)
        {
            ToyLog.Error("Bad launch argument", exception);
            launchError = exception.Message;
            return new LaunchOptions(PeerRole.Solo, LaunchOptions.DefaultPort);
        }
    }

    /// <summary>Finds the hex under a screen position.</summary>
    /// <remarks>
    /// <para>Purpose: Chains the camera's ray pick and the layout's inverse into one lookup.</para>
    /// <para>When to use: On a mouse click.</para>
    /// <para>Expected outcome: The hex, which may be off the board, or null when the ray misses the plane.</para>
    /// </remarks>
    /// <exception cref="OverflowException">The plane point is not finite, or too far away for an integer coordinate.</exception>
    private HexCoordinate? HexUnder(Vector2 screenPosition) =>
        _cameraRig.PickPlane(screenPosition) is { } point ? _layout.HexAt(point) : null;

    /// <summary>Makes a state current and shows it everywhere.</summary>
    /// <remarks>
    /// <para>Purpose: The one path from input, through state, to the display.</para>
    /// <para>When to use: At startup and after every input that may change the state.</para>
    /// <para>Expected outcome: The board view and the side panel show the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ApplyState(BoardState state)
    {
        _state = state;
        _boardView.ShowState(state);
        _selectionPanel.ShowState(state);
    }
}
