using AgentWars.Core.Logging;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Settings;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Plays the client's two chimes.</summary>
/// <remarks>
/// <para>Purpose: Holds one audio player, asks <see cref="ReadyChime"/> when a chime is due and plays it at the saved volume. The chime's own switches and volume are read from the settings each time, so a change takes effect at once.</para>
/// <para>When to use: One for each match or replay, a child of the chrome. Call <see cref="Feed"/> after each redraw of the Ready button and <see cref="ViewShown"/> when a view is shown for good.</para>
/// <para>Expected outcome: A sound, or silence when the choice is off, the volume is zero or the sound is missing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ChimePlayer : Node
{
    /// <summary>The sound for a turn that waits for the player.</summary>
    private const string ReadyPath = "res://Assets/Sounds/ready.wav";
    /// <summary>The sound for a finished match.</summary>
    private const string OverPath = "res://Assets/Sounds/match_over.wav";

    /// <summary>The node that plays the chimes.</summary>
    private readonly AudioStreamPlayer _player = new() { Name = "Chime" };
    /// <summary>Decides which chime a view calls for.</summary>
    private readonly ReadyChime _decider;
    /// <summary>The settings that say whether chimes play.</summary>
    private readonly ClientSettings _settings;

    /// <summary>Makes a player.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the decider and the settings.</para>
    /// <para>When to use: When the chrome is made.</para>
    /// <para>Expected outcome: A node to add to the tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The saved choices.</param>
    /// <param name="isReplay">Whether the chrome sits over a replay, which never chimes.</param>
    public ChimePlayer(ClientSettings settings, bool isReplay)
    {
        _settings = settings;
        _decider = new ReadyChime(isReplay);
    }

    /// <inheritdoc />
    public override void _Ready() => AddChild(_player);

    /// <summary>Takes the Ready button's state.</summary>
    /// <remarks>
    /// <para>Purpose: Plays the single chime when due.</para>
    /// <para>When to use: After each redraw of the button.</para>
    /// <para>Expected outcome: A sound or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The button's state.</param>
    /// <param name="awaitingCommanders">Whether a seat that plays itself has yet to commit.</param>
    public void Feed(ReadyState state, bool awaitingCommanders = false) => Play(_decider.OnReady(state, awaitingCommanders));

    /// <summary>Takes the news that a view is shown.</summary>
    /// <remarks>
    /// <para>Purpose: Plays the double chime once when the match is over.</para>
    /// <para>When to use: When a view is shown for good.</para>
    /// <para>Expected outcome: A sound or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasResult">Whether the view holds the match's result.</param>
    public void ViewShown(bool hasResult) => Play(_decider.OnViewShown(hasResult));

    /// <summary>Plays a chime if the choices allow it.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the switch and the volume. Volume 0 plays nothing.</para>
    /// <para>When to use: By <see cref="Feed"/> and <see cref="ViewShown"/>.</para>
    /// <para>Expected outcome: The sound starts, or one log line says it is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The chime that is due, or null.</param>
    private void Play(ChimeKind? kind)
    {
        ClientPreferences choices = _settings.Current;
        if (kind is not { } due || choices.Volume <= 0 || !(due == ChimeKind.Ready ? choices.ReadyChime : choices.EndChime))
        {
            return;
        }

        AudioStream? stream = ResourceLoader.Load<AudioStream>(due == ChimeKind.Ready ? ReadyPath : OverPath);
        if (stream is null)
        {
            GameLog.Info("A chime sound could not be loaded");
            return;
        }

        _player.Stream = stream;
        _player.VolumeDb = Mathf.LinearToDb(choices.Volume / 100f);
        _player.Play();
    }
}
