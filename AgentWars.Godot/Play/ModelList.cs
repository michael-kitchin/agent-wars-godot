using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Host.Commanders;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Loads the model list on a worker and tells the screen when it changed.</summary>
/// <remarks>
/// <para>Purpose: Every commander popover shares one list, as the reference's do. The list loads when a row first has a key and again when the refresh button is pressed, and never on the thread that draws.</para>
/// <para>When to use: By the new-game screen.</para>
/// <para>Expected outcome: <see cref="Updated"/> runs on the main thread after each load. A load that fails keeps the old list and says why in <see cref="Status"/>, with no key in the text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ModelList : IDisposable
{
    /// <summary>The shelf that holds the models and fetches them.</summary>
    private readonly ModelShelf _shelf;

    /// <summary>The key of a fetch that waits for the one in flight.</summary>
    private ApiKey? _queued;

    /// <summary>Cancels the fetch in flight.</summary>
    private CancellationTokenSource? _cancel;

    /// <summary>Makes the list around a shelf.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the shelf that the led seats also use.</para>
    /// <para>When to use: When the client starts.</para>
    /// <para>Expected outcome: A list that has not loaded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shelf">The shelf.</param>
    public ModelList(ModelShelf shelf)
    {
        ArgumentNullException.ThrowIfNull(shelf);
        _shelf = shelf;
    }

    /// <summary>Raised on the main thread when the list or the status changed.</summary>
    public event Action? Updated;

    /// <summary>Gives the shelf.</summary>
    /// <remarks>
    /// <para>Purpose: The match request names it, so the led seats call the same client.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: The same shelf each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ModelShelf Shelf => _shelf;

    /// <summary>Gives the models of the last good load.</summary>
    /// <remarks>
    /// <para>Purpose: The model list of a popover.</para>
    /// <para>When to use: When a popover is drawn.</para>
    /// <para>Expected outcome: Empty until a load worked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<OpenRouterModel> Models => _shelf.Models;

    /// <summary>Says what the last load did, in one line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes these to its activity log. This screen has none yet, so the popover shows the line under the model row.</para>
    /// <para>When to use: When a popover is drawn or updated.</para>
    /// <para>Expected outcome: Empty when nothing needs saying.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Status { get; private set; } = string.Empty;

    /// <summary>Whether a load is running.</summary>
    /// <remarks>
    /// <para>Purpose: The refresh button waits while one runs.</para>
    /// <para>When to use: When a popover is drawn.</para>
    /// <para>Expected outcome: True from the start of a load until it ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Loading { get; private set; }

    /// <summary>Whether a load was ever started.</summary>
    /// <remarks>
    /// <para>Purpose: The first row with a key loads the list once, without a click.</para>
    /// <para>When to use: By the screen after a row gained a key.</para>
    /// <para>Expected outcome: False until <see cref="Refresh"/> ran.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Started { get; private set; }

    /// <summary>Loads the list with a key.</summary>
    /// <remarks>
    /// <para>Purpose: The refresh button and the first key. A request that comes while one runs waits and then loads with its own key.</para>
    /// <para>When to use: When a row first has a key, and when the refresh button is pressed with a key in the field.</para>
    /// <para>Expected outcome: A load starts on a worker, or is queued. Without a key it only says "No API key set."</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The key, or null when the field is empty.</param>
    public void Refresh(ApiKey? key)
    {
        if (key is null)
        {
            Status = "No API key set.";
            Updated?.Invoke();
            return;
        }

        Started = true;
        if (Loading)
        {
            _queued = key;
            return;
        }

        Loading = true;
        Status = "Loading models…";
        Updated?.Invoke();
        _cancel = new CancellationTokenSource();
        CancellationToken token = _cancel.Token;
        _ = Task.Run(() => LoadAsync(key, token));
    }

    /// <summary>Stops a running load and releases the shelf.</summary>
    /// <remarks>
    /// <para>Purpose: The client is closing.</para>
    /// <para>When to use: When the client exits.</para>
    /// <para>Expected outcome: The load ends without a result, and the shelf is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        _queued = null;
        _cancel?.Cancel();
        _cancel?.Dispose();
        _shelf.Dispose();
    }

    /// <summary>Runs one load on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the list, then hands the result to the main thread.</para>
    /// <para>When to use: By <see cref="Refresh"/>.</para>
    /// <para>Expected outcome: The status says nothing after a good list, "Models: {error}" after a failure, and that none were listed for an empty list.</para>
    /// <para>Exceptions: None. A failure is logged as a fixed line without its text.</para>
    /// </remarks>
    /// <param name="key">The key.</param>
    /// <param name="token">The token that ends the load.</param>
    private async Task LoadAsync(ApiKey key, CancellationToken token)
    {
        string status;
        try
        {
            ModelListResult result = await _shelf.RefreshAsync(key, token).ConfigureAwait(false);
            status = result.Error is { } error ? "Models: " + error : _shelf.Models.IsEmpty ? "No models were listed." : string.Empty;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception exception)
        {
            GameLog.Info("The model list failed with {0}", exception.GetType().Name);
            status = "Models: The list could not be loaded.";
        }

        Callable.From(() => Finished(status)).CallDeferred();
    }

    /// <summary>Takes a finished load on the main thread.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the result and starts the load that waited.</para>
    /// <para>When to use: Deferred from the worker.</para>
    /// <para>Expected outcome: The screen is told, and a queued key loads next.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="status">The line to show.</param>
    private void Finished(string status)
    {
        Loading = false;
        Status = status;
        Updated?.Invoke();
        if (_queued is { } next)
        {
            _queued = null;
            Refresh(next);
        }
    }
}
