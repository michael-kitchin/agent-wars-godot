using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;

namespace AgentWars.Presentation.Lobby;

/// <summary>Holds the key of each row of the new-game screen, in memory, and keeps it in step with the screen's model.</summary>
/// <remarks>
/// <para>Purpose: A key never enters the model, which only says through <see cref="CommanderChoice.HasKey"/> whether a row has one. The rows' keys live here, by row, as values of a type that this project never names, so that no type of the presentation can hold a key. A key that the player typed or cleared is the player's own word and outlives a redraw of a model that has not yet heard of it, which happens when the model list loads at the moment a key is accepted.</para>
/// <para>When to use: By the client's keys for the new-game screen, once for each screen.</para>
/// <para>Expected outcome: Each row's key matches the row's <see cref="CommanderChoice.HasKey"/> once the model has caught up. No key, and nothing typed, is ever logged.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyKeyRows<TKey>
    where TKey : class
{
    /// <summary>One row's key and whether the player gave it.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="Follow"/> tell a key that the model's flag decides from one that the player typed.</para>
    /// <para>When to use: Held in <see cref="_rows"/>.</para>
    /// <para>Expected outcome: An immutable pair.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Key">The key, or null.</param>
    /// <param name="ByHand">Whether the player typed this key.</param>
    private readonly record struct Held(TKey? Key, bool ByHand);

    /// <summary>The key of each commander row.</summary>
    private readonly List<Held> _rows = [];

    /// <summary>Gives the key that the client remembers.</summary>
    private readonly Func<TKey?> _remembered;

    /// <summary>Makes a key from typed text, and throws <see cref="ArgumentException"/> for a text that is no usable key.</summary>
    private readonly Func<string, TKey> _make;

    /// <summary>The generation of the lobby model that the keys last followed.</summary>
    private int _generation = -1;

    /// <summary>Makes empty rows.</summary>
    /// <remarks>
    /// <para>Purpose: Binds the rows to the remembered key, which a row starts from, and to the way a typed text becomes a key.</para>
    /// <para>When to use: Once, when the client's keys are made.</para>
    /// <para>Expected outcome: No row holds a key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="remembered">Gives the remembered key, or null.</param>
    /// <param name="make">Makes a key from a trimmed, non-empty text, and throws <see cref="ArgumentException"/> when the text is refused.</param>
    public LobbyKeyRows(Func<TKey?> remembered, Func<string, TKey> make)
    {
        ArgumentNullException.ThrowIfNull(remembered);
        ArgumentNullException.ThrowIfNull(make);
        _remembered = remembered;
        _make = make;
    }

    /// <summary>Gives a row's key.</summary>
    /// <remarks>
    /// <para>Purpose: The model list is loaded with it, and the match starts with it.</para>
    /// <para>When to use: By the client, never by a view.</para>
    /// <para>Expected outcome: The key, or null for a row without one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    public TKey? KeyOf(int row) => row >= 0 && row < _rows.Count ? _rows[row].Key : null;

    /// <summary>Gives the first key that any row holds.</summary>
    /// <remarks>
    /// <para>Purpose: The model list loads with a row's key when one first appears.</para>
    /// <para>When to use: After a row gained a key.</para>
    /// <para>Expected outcome: The key of the first row that has one, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TKey? FirstKey => _rows.Select(held => held.Key).FirstOrDefault(key => key is not null);

    /// <summary>Sets a row's key from the text the player typed.</summary>
    /// <remarks>
    /// <para>Purpose: The key field is left or Enter is pressed. The text is trimmed. An empty text forgets the row's key. A text that the key maker refuses is not kept, and neither it nor the exception is logged.</para>
    /// <para>When to use: By the popover when the key field commits.</para>
    /// <para>Expected outcome: True when the row's key changed to a usable key or was cleared. False when the text was refused or the same. A kept key stays with the row until the player clears it, whatever the model's flag says in the meantime.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    /// <param name="text">The typed text.</param>
    /// <param name="refused">Set to true when the text was not a usable key.</param>
    public bool Accept(int row, string text, out bool refused)
    {
        refused = false;
        string trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return Set(row, null, false);
        }

        try
        {
            return Set(row, _make(trimmed), true);
        }
        catch (ArgumentException)
        {
            refused = true;
            return false;
        }
    }

    /// <summary>Puts the keys in step with a model.</summary>
    /// <remarks>
    /// <para>Purpose: Rows are added, removed and rebuilt by the screen's model. A new row copies the key of the AI row above, a removed row drops its key, and rebuilt rows start again with only the first AI row holding the remembered key.</para>
    /// <para>When to use: Each time the screen's model changes.</para>
    /// <para>Expected outcome: A key for every row whose choice says it has one, and none for the others, except that a key the player typed is kept until the player clears it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    public void Follow(LobbyModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (model.Generation != _generation)
        {
            _generation = model.Generation;
            _rows.Clear();
            for (int row = 0; row < model.Rows.Length; row++)
            {
                _rows.Add(new Held(model.CommanderAt(row).HasKey ? _remembered() : null, false));
            }

            return;
        }

        while (_rows.Count > model.Rows.Length)
        {
            _rows.RemoveAt(_rows.Count - 1);
        }

        for (int row = 0; row < model.Rows.Length; row++)
        {
            if (row >= _rows.Count)
            {
                _rows.Add(default);
            }

            if (!model.CommanderAt(row).HasKey)
            {
                if (!_rows[row].ByHand)
                {
                    _rows[row] = default;
                }
            }
            else if (_rows[row].Key is null)
            {
                _rows[row] = new Held(SourceAbove(model, row) ?? _remembered(), false);
            }
        }
    }

    /// <summary>Copies the key that a row's copy button names onto the row.</summary>
    /// <remarks>
    /// <para>Purpose: The copy button copies the key with the rest, from the AI row above, or from the remembered key for Copy from Last Game.</para>
    /// <para>When to use: When a copy button is pressed, before the model copies the rest.</para>
    /// <para>Expected outcome: The row holds the source's key, or none when the source has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model before the copy.</param>
    /// <param name="row">The row's index from 0.</param>
    public void Copy(LobbyModel model, int row)
    {
        ArgumentNullException.ThrowIfNull(model);
        ImmutableArray<SeatKind> kinds = [.. model.Rows.Select(candidate => candidate.Kind)];
        if (CommanderCopy.ButtonFor(kinds, model.ObserveOnly, row, model.LastGame.HasPreviousGame) is not { Disabled: false } button)
        {
            return;
        }

        Set(row, button.Source == CopySource.PreviousGame ? _remembered() : CommanderCopy.PreviousAiRow(kinds, row) is { } above ? KeyOf(above) : null, false);
    }

    /// <summary>Sets or clears one row's key.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the list long enough.</para>
    /// <para>When to use: By <see cref="Accept"/> and <see cref="Copy"/>.</para>
    /// <para>Expected outcome: True when the stored key changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    /// <param name="key">The key, or null.</param>
    /// <param name="byHand">Whether the player typed the key.</param>
    private bool Set(int row, TKey? key, bool byHand)
    {
        while (_rows.Count <= row)
        {
            _rows.Add(default);
        }

        bool changed = !EqualityComparer<TKey>.Default.Equals(_rows[row].Key, key);
        _rows[row] = new Held(key, byHand && key is not null);
        return changed;
    }

    /// <summary>Finds the key of the AI row above a row.</summary>
    /// <remarks>
    /// <para>Purpose: Add another opponent copies the key of the previous AI row.</para>
    /// <para>When to use: By <see cref="Follow"/>.</para>
    /// <para>Expected outcome: The key, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="row">The row's index from 0.</param>
    private TKey? SourceAbove(LobbyModel model, int row)
    {
        for (int above = row - 1; above >= 0; above--)
        {
            if (model.Rows[above].Kind == SeatKind.Ai && KeyOf(above) is { } key)
            {
                return key;
            }
        }

        return null;
    }
}
