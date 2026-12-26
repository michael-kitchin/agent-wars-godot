using System.Diagnostics;
using AgentWars.Core.Logging;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Builds the scene of a previewed map a step at a time.</summary>
/// <remarks>
/// <para>Purpose: Lighting, a camera and the terrain, as the match has, without units or labels. The global map's scene takes most of a second, so it
/// is built over several frames, and the splash bar keeps moving meanwhile.</para>
/// <para>When to use: By <see cref="LobbyPreview"/>: call <see cref="RunNext"/> once a frame until <see cref="IsDone"/>, then take the parts. The scene
/// stays hidden until the preview shows it.</para>
/// <para>Expected outcome: A scene that fits the whole map in the window.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PreviewBuild
{
    /// <summary>The steps of the build.</summary>
    private readonly FrameSteps _steps = new();

    /// <summary>The map's ID, for the log.</summary>
    private readonly string _mapId;

    /// <summary>The worker's images, which the build's material step uploads and releases.</summary>
    private readonly TerrainImages _images;

    /// <summary>The milliseconds that the steps have taken together.</summary>
    private long _milliseconds;

    /// <summary>The number of the step that runs next.</summary>
    private int _number = 1;

    /// <summary>Sets up the build.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the steps without running one.</para>
    /// <para>When to use: When a load finishes.</para>
    /// <para>Expected outcome: An empty, hidden root under <paramref name="parent"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parent">The node that the scene goes under.</param>
    /// <param name="mapId">The map's ID.</param>
    /// <param name="loaded">The loaded map.</param>
    public PreviewBuild(Node3D parent, string mapId, LoadedMap loaded)
    {
        _mapId = mapId;
        _images = loaded.Content.Images;
        Root = new Node3D { Name = "PreviewScene", Visible = false };
        parent.AddChild(Root);
        _steps.Add(
            () =>
            {
                Bands = new LookBands(MapLighting.AddTo(Root));
                Rig = new CameraRig { Name = "CameraRig" };
                Root.AddChild(Rig);
                Scene = new MapScene { Name = "Preview" };
                Root.AddChild(Scene);
                _steps.Add([.. Scene.BuildSteps(loaded.Content), Configure]);
            });
    }

    /// <summary>The node that holds the scene.</summary>
    public Node3D Root { get; }

    /// <summary>The scene, set by the first step.</summary>
    public MapScene Scene { get; private set; } = null!;

    /// <summary>The camera, set by the first step.</summary>
    public CameraRig Rig { get; private set; } = null!;

    /// <summary>The look bands of the scene's lights, set by the first step.</summary>
    public LookBands Bands { get; private set; } = null!;

    /// <summary>Gets whether every step has run.</summary>
    public bool IsDone => !_steps.HasMore;

    /// <summary>Runs the next step and logs its time.</summary>
    /// <remarks>
    /// <para>Purpose: One piece of the build, measured.</para>
    /// <para>When to use: Once a frame on the main thread.</para>
    /// <para>Expected outcome: One Debug line, and after the last step one Info line with the whole time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void RunNext()
    {
        var clock = Stopwatch.StartNew();
        _steps.RunNext();
        _milliseconds += clock.ElapsedMilliseconds;
        GameLog.Debug("Map preview of {0}: build step {1} took {2} ms", _mapId, _number++, clock.ElapsedMilliseconds);
        if (IsDone)
        {
            GameLog.Debug("Map preview of {0} built on the main thread in {1} ms", _mapId, _milliseconds);
        }
    }

    /// <summary>Frees the scene and forgets the rest of the build.</summary>
    /// <remarks>
    /// <para>Purpose: A preview that is closed, replaced or handed to a start must not be built further.</para>
    /// <para>When to use: While the build runs. The preview frees a finished scene itself.</para>
    /// <para>Expected outcome: The nodes are freed at once, so their textures do not stay beside the next ones. Images that no step uploaded yet
    /// are released too, because a start makes its own and the global map's are hundreds of megabytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Drop()
    {
        _steps.Drop();

        // Releasing images that the material step already released does nothing.
        _images.Release();
        Root.GetParent()?.RemoveChild(Root);
        Root.Free();
    }

    /// <summary>Points the camera at the whole map.</summary>
    /// <remarks>
    /// <para>Purpose: The last step, which needs the built ground.</para>
    /// <para>When to use: By the steps.</para>
    /// <para>Expected outcome: The wide view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Configure()
    {
        SurfaceFrame frame = Scene.Ground.Surface.Frame;
        Rig.Configure(frame.WorldWidth, frame.WorldDepth, frame.Wraps, "wide", (0.0, 0.0), 0.0);
    }
}
