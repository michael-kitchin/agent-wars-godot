using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Presentation.Map;
using Godot;
using DocShotCatalog = AgentWars.Presentation.Map.DocShots;

namespace AgentWars.Godot.DocShots;

/// <summary>Runs the staging of one documentation shot and writes the crop rectangle beside the picture.</summary>
/// <remarks>
/// <para>Purpose: The <c>docshot=</c> option. It makes the window borderless at the size that <c>--resolution</c> gave, because the screen's work area is too low for a titled window of 1,036 pixels. It waits for the shot's screen, stages its state, and writes <c>&lt;picture&gt;.json</c> with the crop rectangle in window pixels, so that the driver crops at 100% scale and never guesses a pixel.</para>
/// <para>When to use: <see cref="MapScreenshot"/> makes one when its <see cref="MapScreenshot.DocShot"/> is set.</para>
/// <para>Expected outcome: <see cref="Step"/> returns true once the state stands. <see cref="WriteSidecar"/> then writes <c>{"crop": [x, y, w, h], "window": [w, h]}</c>, with <c>"crop": null</c> for a whole window.</para>
/// <para>Exceptions: None. A window of the wrong size or a shot that cannot be staged logs an error and the screenshot exits with 1.</para>
/// </remarks>
internal sealed class DocShotDirector
{
    private readonly DocShot _shot;
    private readonly IDocShotScene _scene;
    private Vector2I _size;
    private int _frames;
    private bool _checked;

    /// <summary>Makes the director for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the staging of the shot.</para>
    /// <para>When to use: Once, when the screenshot node is ready.</para>
    /// <para>Expected outcome: A director that has staged nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public DocShotDirector(DocShot shot)
    {
        _shot = shot;
        _scene = DocShotScenes.For(shot);
    }

    /// <summary>Whether the screenshot must wait for the client to say that a map is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: A hosted lobby never starts a match, so its shot waits for the lobby and not for a drawn map.</para>
    /// <para>When to use: By <see cref="MapScreenshot"/>.</para>
    /// <para>Expected outcome: False only for the shots of the hosted lobby.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool WaitsForClient => DocShotCatalog.ContextOf(_shot) != DocShotContext.HostLobby;

    /// <summary>Where to save what the window showed when a shot could not be staged, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A shot that fails leaves a picture of its state, so the cause can be seen.</para>
    /// <para>When to use: Set before the first step.</para>
    /// <para>Expected outcome: A PNG at the path after a failure. The driver never copies it into the documents.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? FailurePicture { get; set; }

    /// <summary>Whether the window did not get the size that was asked for.</summary>
    public bool Failed { get; private set; }

    /// <summary>Makes the window borderless at the size of <c>--resolution</c>, at the top left of the screen.</summary>
    /// <remarks>
    /// <para>Purpose: A titled window cannot show 1,036 pixels on a screen whose work area is 1,040 high.</para>
    /// <para>When to use: Once, when the screenshot node is ready.</para>
    /// <para>Expected outcome: A borderless window of the asked size. Without <c>--resolution</c> the window keeps its current size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void PrepareWindow()
    {
        _size = AskedSize(OS.GetCmdlineArgs()) ?? DisplayServer.WindowGetSize();
        DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, true);
        DisplayServer.WindowSetSize(_size);
        DisplayServer.WindowSetPosition(Vector2I.Zero);
    }

    /// <summary>Reads the size that <c>--resolution</c> asked for.</summary>
    /// <remarks>
    /// <para>Purpose: Godot may clamp a window to the screen, so the asked size comes from the arguments.</para>
    /// <para>When to use: By <see cref="PrepareWindow"/>.</para>
    /// <para>Expected outcome: The size, or null when the argument is absent or not <c>WxH</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The command line arguments.</param>
    internal static Vector2I? AskedSize(string[] arguments)
    {
        for (int index = 0; index < arguments.Length; index++)
        {
            string? value = arguments[index] == "--resolution" && index + 1 < arguments.Length ? arguments[index + 1] : arguments[index].StartsWith("--resolution=", StringComparison.Ordinal) ? arguments[index]["--resolution=".Length..] : null;
            string[]? parts = value?.Split('x');
            if (parts is { Length: 2 } && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int width) && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int height) && width > 0 && height > 0)
            {
                return new Vector2I(width, height);
            }
        }

        return null;
    }

    /// <summary>Takes one step toward the staged state.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the window's size once, waits for the shot's screen, and stages the state.</para>
    /// <para>When to use: Each frame, once the client says it is ready.</para>
    /// <para>Expected outcome: True once the state stands. After the scene's frame limit without it, <see cref="Failed"/> turns true and an error names the shot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    public bool Step(SceneTree tree)
    {
        if (!_checked)
        {
            _checked = true;
            Vector2I seen = (Vector2I)tree.Root.GetVisibleRect().Size;
            if (seen != _size)
            {
                Fail($"The window is {seen.X} by {seen.Y}, not the {_size.X} by {_size.Y} that --resolution asked for");
                return false;
            }
        }

        // The pointer waits over the empty part of the right rail, so that no tip opens under it before a shot moves it.
        if (_frames % 30 == 0 && !DocShotParts.PointerMoved)
        {
            Input.WarpMouse(new Vector2(_size.X - 30f, _size.Y - 200f));
        }

        if (_scene.CanTry(tree) && _scene.TryStage(tree))
        {
            return true;
        }

        if (++_frames > _scene.FrameLimit)
        {
            if (FailurePicture is not null)
            {
                tree.Root.GetTexture().GetImage().SavePng(FailurePicture);
            }

            Fail("The state could not be staged in time");
        }

        return false;
    }

    /// <summary>The picture that the shot's scene drew itself, or null to save the window.</summary>
    /// <remarks>
    /// <para>Purpose: A token on a transparent background is not in the window.</para>
    /// <para>When to use: When the picture is saved.</para>
    /// <para>Expected outcome: The scene's image, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    public Image? Picture(SceneTree tree) => _scene.Picture(tree);

    /// <summary>Writes the crop rectangle beside the picture.</summary>
    /// <remarks>
    /// <para>Purpose: The driver crops the saved window with it.</para>
    /// <para>When to use: After the picture was saved.</para>
    /// <para>Expected outcome: A file named like the picture with <c>.json</c> added, in invariant formatting.</para>
    /// <para>Exceptions: None. A failed write is logged.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    /// <param name="picturePath">The picture's path.</param>
    public void WriteSidecar(SceneTree tree, string picturePath)
    {
        Rect2I? crop = _scene.CropRect(tree);
        string rectangle = crop is { } rect ? string.Create(CultureInfo.InvariantCulture, $"[{rect.Position.X}, {rect.Position.Y}, {rect.Size.X}, {rect.Size.Y}]") : "null";
        string json = string.Create(CultureInfo.InvariantCulture, $"{{\"crop\": {rectangle}, \"window\": [{_size.X}, {_size.Y}]}}\n");
        try
        {
            File.WriteAllText(picturePath + ".json", json);
        }
        catch (IOException exception)
        {
            GameLog.Error(exception, "The crop rectangle of the shot {0} could not be saved", DocShotCatalog.Name(_shot));
        }
    }

    private void Fail(string reason)
    {
        Failed = true;
        GameLog.Error(new InvalidOperationException(reason), "The shot {0} could not be made: {1}", DocShotCatalog.Name(_shot), reason);
    }
}
