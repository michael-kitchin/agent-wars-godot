using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Lobby;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Owns the faint map behind the title screen.</summary>
/// <remarks>
/// <para>Purpose: Shows the new-game screen's preview of its first map under a dark scrim on the title screen, loaded in the background so the buttons work at once. A failed or missing load leaves the plain background. When New game opens on the same map, the loaded preview is kept, because the lobby takes over the same <see cref="LobbyPreview"/>.</para>
/// <para>When to use: One for the client, made after the title screen and the preview. <see cref="SetMaps"/> is called when the installed maps are known.</para>
/// <para>Expected outcome: <see cref="IsLoading"/> is true from the request until the picture or a failure, which a later spinner can read. <see cref="IsSettled"/> is true once the backdrop is drawn, has failed, or has nothing to draw.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TitleBackdrop
{
    private readonly TitleScreen _title;

    private readonly LobbyPreview _preview;

    private readonly Func<bool> _lobbyShown;

    private ImmutableArray<MapSummary> _maps = [];

    private bool _drawn;

    private bool _failed;

    /// <summary>Makes the backdrop and follows the title screen and the preview.</summary>
    /// <remarks>
    /// <para>Purpose: Wires the three together.</para>
    /// <para>When to use: Once, when the client is built.</para>
    /// <para>Expected outcome: Nothing loads until the maps are known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="title">The title screen.</param>
    /// <param name="preview">The preview that draws the map.</param>
    /// <param name="lobbyShown">Tells whether the new-game screen is on screen.</param>
    public TitleBackdrop(TitleScreen title, LobbyPreview preview, Func<bool> lobbyShown)
    {
        _title = title;
        _preview = preview;
        _lobbyShown = lobbyShown;
        preview.StatusChanged += OnStatus;
        preview.Failed += () =>
        {
            _failed = true;
            _title.SetBackdropDrawn(false);
            _title.SetBackdropLoading(false);
        };
        title.VisibilityChanged += OnTitleVisibility;
    }

    /// <summary>Gets whether the map is being loaded for the title screen.</summary>
    /// <remarks>
    /// <para>Purpose: A spinner in the footer shows while the load takes long.</para>
    /// <para>When to use: Read each frame by the spinner.</para>
    /// <para>Expected outcome: True while the title screen waits for the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsLoading => _title.Visible && !_maps.IsDefaultOrEmpty && !_drawn && !_failed;

    /// <summary>Gets whether a picture of the title screen may be taken.</summary>
    /// <remarks>
    /// <para>Purpose: <c>screenshot=</c> waits for the backdrop or its failure.</para>
    /// <para>When to use: Read by the screenshot's readiness check.</para>
    /// <para>Expected outcome: True when drawn, failed, or when there is no map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsSettled => !IsLoading;

    /// <summary>Takes the installed maps and starts the backdrop when the title screen shows.</summary>
    /// <remarks>
    /// <para>Purpose: The map is known only after the read.</para>
    /// <para>When to use: When the installed maps were read.</para>
    /// <para>Expected outcome: The preview is asked for the first map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The installed maps.</param>
    public void SetMaps(ImmutableArray<MapSummary> maps)
    {
        _maps = maps;
        Start();
    }

    private void Start()
    {
        if (!_title.Visible || _maps.IsDefaultOrEmpty)
        {
            return;
        }

        _failed = false;
        _title.SetBackdropLoading(true);
        _preview.UseForTitle(TitleBackdropChoice.MapFor(null, _maps));
    }

    private void OnStatus(string? loading, bool drawn)
    {
        _drawn = drawn && _title.Visible;
        _title.SetBackdropDrawn(_drawn);
        _title.SetBackdropLoading(IsLoading);
    }

    private void OnTitleVisibility()
    {
        if (_title.Visible)
        {
            _drawn = false;
            Start();
            return;
        }

        _title.SetBackdropDrawn(false);
        _title.SetBackdropLoading(false);
        Callable.From(() =>
        {
            if (!_title.Visible && !_lobbyShown())
            {
                _preview.Close();
            }
        }).CallDeferred();
    }
}
