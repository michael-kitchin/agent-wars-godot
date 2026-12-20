using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Keys;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Godot.Play;

/// <summary>Holds the keys of the new-game screen's rows, in memory, and the one remembered key.</summary>
/// <remarks>
/// <para>Purpose: A key never enters the lobby's model, so the rows' keys live in <see cref="LobbyKeyRows{TKey}"/>, by row, and this class keeps them beside the encrypted file that remembers the first AI row's key.</para>
/// <para>When to use: By the new-game screen when a model is shown, when a key is typed, and when a match starts.</para>
/// <para>Expected outcome: Each row's key matches the row's <see cref="CommanderChoice.HasKey"/>. The file changes only at a successful start. No key, and nothing typed, is ever logged.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CommanderKeys
{
    /// <summary>The line shown when the key is saved on this computer.</summary>
    public const string SavedText = "Saved encrypted for your Windows account.";

    /// <summary>The line shown when the key stays in memory.</summary>
    public const string MemoryText = "Kept in memory only.";

    /// <summary>The line shown when a key was refused.</summary>
    public const string RefusedText = "That is not a usable key.";

    /// <summary>The file that holds the remembered key.</summary>
    private readonly KeyFile _file;

    /// <summary>The key of each commander row, or none.</summary>
    private readonly LobbyKeyRows<ApiKey> _rows;

    /// <summary>The key read from the file, or none.</summary>
    private ApiKey? _remembered;

    /// <summary>Makes the keys from a key file.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the remembered key once.</para>
    /// <para>When to use: When the client starts.</para>
    /// <para>Expected outcome: The remembered key is read, or there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="file">The key file.</param>
    public CommanderKeys(KeyFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        _file = file;
        _remembered = file.Load();
        _rows = new LobbyKeyRows<ApiKey>(() => _remembered, text => new ApiKey(text));
    }

    /// <summary>Whether a key is remembered.</summary>
    /// <remarks>
    /// <para>Purpose: The model needs to know whether the first AI row starts with a key.</para>
    /// <para>When to use: When the new-game model is made.</para>
    /// <para>Expected outcome: True when a key was read from the file or kept at the last start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasRemembered => _remembered is not null;

    /// <summary>The key that the client remembers, or null.</summary>
    public ApiKey? Remembered => _remembered;

    /// <summary>Says where the key is kept.</summary>
    /// <remarks>
    /// <para>Purpose: The popover says it in one line.</para>
    /// <para>When to use: Below a key field that holds a key.</para>
    /// <para>Expected outcome: The saved line when this computer can store a key, else the memory line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string WhereText => _file.CanStore ? SavedText : MemoryText;

    /// <summary>Gives a row's key.</summary>
    /// <remarks>
    /// <para>Purpose: The model list is loaded with it.</para>
    /// <para>When to use: By the client, never by a view.</para>
    /// <para>Expected outcome: The key, or null for a row without one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    public ApiKey? KeyOf(int row) => _rows.KeyOf(row);

    /// <summary>Gives the first key that any row holds.</summary>
    /// <remarks>
    /// <para>Purpose: The model list loads with a row's key when one first appears.</para>
    /// <para>When to use: After a row gained a key.</para>
    /// <para>Expected outcome: The key of the first row that has one, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ApiKey? FirstKey => _rows.FirstKey;

    /// <summary>Sets a row's key from the text the player typed.</summary>
    /// <remarks>
    /// <para>Purpose: The key field is left or Enter is pressed. The text is trimmed. An empty text forgets the row's key. A text that <see cref="ApiKey"/> refuses is not kept, and neither it nor the exception is logged.</para>
    /// <para>When to use: By the popover when the key field commits.</para>
    /// <para>Expected outcome: True when the row's key changed to a usable key or was cleared. False when the text was refused or the same. A kept key stays with the row until the player clears it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    /// <param name="text">The typed text.</param>
    /// <param name="refused">Set to true when the text was not a usable key.</param>
    public bool Accept(int row, string text, out bool refused) => _rows.Accept(row, text, out refused);

    /// <summary>Puts the keys in step with a model.</summary>
    /// <remarks>
    /// <para>Purpose: Rows are added, removed and rebuilt by the screen's model. A new row copies the key of the AI row above, a removed row drops its key, and rebuilt rows start again with only the first AI row holding the remembered key.</para>
    /// <para>When to use: Each time the screen's model changes.</para>
    /// <para>Expected outcome: A key for every row whose choice says it has one, and none for the others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    public void Follow(LobbyModel model) => _rows.Follow(model);

    /// <summary>Copies the key that a row's copy button names onto the row.</summary>
    /// <remarks>
    /// <para>Purpose: The copy button copies the key with the rest, from the AI row above, or from the remembered key for Copy from Last Game.</para>
    /// <para>When to use: When a copy button is pressed, before the model copies the rest.</para>
    /// <para>Expected outcome: The row holds the source's key, or none when the source has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model before the copy.</param>
    /// <param name="row">The row's index from 0.</param>
    public void Copy(LobbyModel model, int row) => _rows.Copy(model, row);

    /// <summary>Writes or forgets the remembered key after a successful start.</summary>
    /// <remarks>
    /// <para>Purpose: Applies <see cref="KeyMemoryRule"/> to the first AI row.</para>
    /// <para>When to use: When a match has started from the new-game screen. Never earlier.</para>
    /// <para>Expected outcome: The file holds the first AI row's key, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The choices the match started with.</param>
    public void RememberAfterStart(LobbyModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        int first = Enumerable.Range(0, model.Rows.Length).FirstOrDefault(row => model.Rows[row].Kind == SeatKind.Ai, -1);
        ApiKey? key = first < 0 ? null : KeyOf(first);
        switch (KeyMemoryRule.AfterStart(first >= 0, key is not null))
        {
            case KeyMemoryAction.Save:
                _file.Save(key!);
                _remembered = key;
                break;
            case KeyMemoryAction.Forget:
                _file.Forget();
                _remembered = null;
                break;
            default:
                break;
        }
    }

    /// <summary>Remembers or forgets the first AI side's key after a change during a match.</summary>
    /// <remarks>
    /// <para>Purpose: As at a start, the first AI side's key is the one kept, and an emptied field forgets it.</para>
    /// <para>When to use: When the key of the first AI side changes during a match.</para>
    /// <para>Expected outcome: The key file holds the key, or is emptied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The first AI side's key, or null.</param>
    public void RememberKey(ApiKey? key)
    {
        if (KeyMemoryRule.AfterStart(true, key is not null) == KeyMemoryAction.Save)
        {
            _file.Save(key!);
            _remembered = key;
        }
        else
        {
            _file.Forget();
            _remembered = null;
        }
    }

    /// <summary>Makes the setup of each seat for the host.</summary>
    /// <remarks>
    /// <para>Purpose: Joins each row's choice with its key. A human row has none.</para>
    /// <para>When to use: When the match request is made.</para>
    /// <para>Expected outcome: One entry for each row. A row that cannot plan still gets its setup, and the host plays it with the built-in commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The choices the match starts with.</param>
    public ImmutableArray<CommanderSetup?> Setups(LobbyModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return [.. Enumerable.Range(0, model.Rows.Length).Select(row => model.Rows[row].Kind == SeatKind.Ai
            ? new CommanderSetup(KeyOf(row), model.CommanderAt(row).ModelId, model.CommanderAt(row).Effort, model.CommanderAt(row).Sort)
            : null)];
    }
}
