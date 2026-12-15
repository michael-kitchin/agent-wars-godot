using AgentWars.Presentation.Lobby;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Holds the Game Options popover and the choices that a screen opens with.</summary>
/// <remarks>
/// <para>Purpose: Keeps the new-game screen's option handling out of the screen: the popover, the saved nickname, and the reset that each opening does.</para>
/// <para>When to use: One per new-game screen.</para>
/// <para>Expected outcome: Choices in the popover are applied to the screen's model through the callback given at the start.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class LobbyOptionsHost
{
    /// <summary>Reads the lobby model the options belong to.</summary>
    private readonly Func<LobbyModel?> _model;

    /// <summary>Hands back the lobby model that holds the edited options.</summary>
    private readonly Action<LobbyModel> _use;

    /// <summary>The popover, to add to the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The screen places it among its children.</para>
    /// <para>When to use: Once, when the screen is built.</para>
    /// <para>Expected outcome: A hidden popover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public GameOptionsPopover Popover { get; } = new();

    /// <summary>The nickname that the settings file holds.</summary>
    /// <remarks>
    /// <para>Purpose: A screen that opens starts with it in the nickname field.</para>
    /// <para>When to use: Set by the client before the screen opens.</para>
    /// <para>Expected outcome: Empty when none was saved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string SavedNickname { get; set; } = string.Empty;

    /// <summary>Raised when the player keeps a nickname.</summary>
    /// <remarks>
    /// <para>Purpose: The client saves it in the settings file.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: The text as typed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? NicknameKept;

    /// <summary>Makes the host for a screen.</summary>
    /// <remarks>
    /// <para>Purpose: Binds the popover to the screen's model.</para>
    /// <para>When to use: When the screen is made.</para>
    /// <para>Expected outcome: Choices in the popover call <paramref name="use"/> with the model and its new options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">Gives the screen's current model.</param>
    /// <param name="use">Shows a model.</param>
    public LobbyOptionsHost(Func<LobbyModel?> model, Action<LobbyModel> use)
    {
        _model = model;
        _use = use;
        Popover.Bind(options =>
        {
            if (_model() is { } current)
            {
                _use(current.WithOptions(options));
            }
        });
        Popover.NicknameKept += text => NicknameKept?.Invoke(text);
    }

    /// <summary>Gives the options of a screen that opens.</summary>
    /// <remarks>
    /// <para>Purpose: Each opening resets the choices except the size, picks a month at random and fills the saved nickname.</para>
    /// <para>When to use: When the screen opens.</para>
    /// <para>Expected outcome: Defaults, the previous size, a random month and the saved nickname.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="previous">The options of the last opening.</param>
    /// <returns>The new options.</returns>
    public LobbyOptions Opened(LobbyOptions previous) =>
        LobbyOptions.Opened(previous, SavedNickname, System.Security.Cryptography.RandomNumberGenerator.GetInt32);

    /// <summary>Shows a kept model again as a screen that opens.</summary>
    /// <remarks>
    /// <para>Purpose: The screen opens over a match, or comes back after a match ends, with its map and sides kept and its other choices reset.</para>
    /// <para>When to use: When the screen opens and a model was chosen before.</para>
    /// <para>Expected outcome: The model with new options, or nothing when none was chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chosen">The model chosen before, or null.</param>
    public void Reopen(LobbyModel? chosen)
    {
        if (chosen is not null)
        {
            _use(chosen.WithOptions(Opened(chosen.Options)));
        }
    }

    /// <summary>Opens the popover below its button, or closes it.</summary>
    /// <remarks>
    /// <para>Purpose: The Game Options button toggles it.</para>
    /// <para>When to use: When the button is pressed.</para>
    /// <para>Expected outcome: The popover shows the current options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="anchor">The button.</param>
    public void Toggle(Control anchor)
    {
        if (_model() is { } current)
        {
            Popover.Sync(current.Options);
            Popover.Toggle(anchor);
        }
    }

    /// <summary>Keeps an open popover in step with the model.</summary>
    /// <remarks>
    /// <para>Purpose: The model may change under the popover.</para>
    /// <para>When to use: Whenever the screen shows a model.</para>
    /// <para>Expected outcome: An open popover shows the model's options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    public void Follow(LobbyModel model)
    {
        if (Popover.Visible)
        {
            Popover.Sync(model.Options);
        }
    }
}
