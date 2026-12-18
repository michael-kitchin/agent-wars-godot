using AgentWars.Core.Logging;
using AgentWars.Core.Views;
using AgentWars.Godot.Terrain;
using AgentWars.Host.Clients;
using AgentWars.Presentation.Battles.Entry;

namespace AgentWars.Godot.Battles;

/// <summary>What the opener asks of the battle host around it.</summary>
/// <remarks>
/// <para>Purpose: Keeps the opener within the argument limit and apart from the host's state.</para>
/// <para>When to use: Made once by the battle host.</para>
/// <para>Expected outcome: Plain delegates.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Enter">Takes the made scene and shows the first view. May throw.</param>
/// <param name="Abort">Undoes the entry of a scene that could not be shown. The scene is null when it was not made.</param>
/// <param name="Close">Closes the battle and gives the world map back.</param>
/// <param name="Exit">Asks the host to exit the battle.</param>
internal sealed record BattleOpenerHooks(Action<BattleMap, BattleView> Enter, Action<BattleMap?> Abort, Action Close, Action Exit);

/// <summary>Waits for a battle's turn and the world map, loads the battle's scene and opens it.</summary>
/// <remarks>
/// <para>Purpose: The opening of a battle, apart from playing it. It follows <see cref="BattleOpening"/>: the turn that led to the battle plays first, and a battle that never opened is dropped when the match ends or its end notice arrives first.</para>
/// <para>When to use: One for a battle host, called each frame while no scene is shown.</para>
/// <para>Expected outcome: The scene is opened once, or the battle is dropped, or <see cref="Failed"/> is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="parts">The match's parts.</param>
/// <param name="loading">The load of the scene.</param>
/// <param name="items">The battle updates that wait, shared with the host.</param>
/// <param name="hooks">What the host does at each point.</param>
internal sealed class BattleOpener(BattleHostParts parts, BattleLoading loading, List<BattleArrived> items, BattleOpenerHooks hooks)
{
    /// <summary>Whether the scene could not be shown.</summary>
    /// <remarks>
    /// <para>Purpose: A scene that could not be shown only waits for the battle to end.</para>
    /// <para>When to use: Read by the host.</para>
    /// <para>Expected outcome: True after a failure, until <see cref="Reset"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Failed { get; private set; }

    /// <summary>The turn of the newest world view that was released to the screen, or null when none was.</summary>
    private int? _newestReleased;

    /// <summary>Notes the turn of a world view that was released to the screen.</summary>
    /// <remarks>
    /// <para>Purpose: A battle waits until the view of its turn was released.</para>
    /// <para>When to use: For every view that leaves the queue and the holds.</para>
    /// <para>Expected outcome: The newest turn is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn of the view.</param>
    public void Released(int turn) => _newestReleased = turn;

    /// <summary>Gives the facts that decide whether a battle may open.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds <see cref="BattleOpening"/>.</para>
    /// <para>When to use: By <see cref="LetsPass"/> and <see cref="Step"/>.</para>
    /// <para>Expected outcome: The facts for the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle's first view.</param>
    private BattleOpeningInput Input(BattleView view) =>
        new(view.StrategicTurn, _newestReleased, parts.WorldBusy(), parts.MatchOver(), items.Any(item => item.Notice is { Ended: true }));

    /// <summary>Tells whether a world view that arrives now goes straight to the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The turn that leads to a battle plays before the battle opens, and a notice of a battle that this client does not see holds nothing back. A view kept behind such a notice would stay behind it, because no battle closes to release it.</para>
    /// <para>When to use: By the host's queue, while no battle is on screen.</para>
    /// <para>Expected outcome: False while a scene loads or could not be shown, and for a view of a later turn than the battle that waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn of the view.</param>
    public bool LetsPass(int turn) =>
        !Failed && !loading.Running && items.Count > 0 && (items.Select(item => item.View).FirstOrDefault(view => view is not null) is not { } waiting || BattleOpening.Passes(Input(waiting), turn));

    /// <summary>Clears the failure when the battle closes.</summary>
    /// <remarks>
    /// <para>Purpose: The next battle starts clean.</para>
    /// <para>When to use: When the battle closes.</para>
    /// <para>Expected outcome: No failure.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reset() => Failed = false;

    /// <summary>Waits for the world map and the load, and opens the scene.</summary>
    /// <remarks>
    /// <para>Purpose: Runs one frame of the opening.</para>
    /// <para>When to use: Each frame while no scene is shown and nothing plays.</para>
    /// <para>Expected outcome: Starts the load, opens the scene, or drops the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public void Step(double delta)
    {
        if (Failed)
        {
            // A scene that could not be shown only waits for the battle to end. A next battle behind the end stays queued, because the host waits for it.
            int end = items.FindIndex(item => item.Notice is { Ended: true });
            items.RemoveRange(0, end < 0 ? items.Count : end + 1);
            if (end >= 0)
            {
                hooks.Close();
            }

            return;
        }

        if (!loading.Running)
        {
            Begin();
            return;
        }

        if (items.Any(item => item.Notice is { Ended: true } || (item.View is { } other && other.Id != loading.BattleId)))
        {
            AbandonLoad();
            return;
        }

        if (loading.Done(delta))
        {
            FinishOpen();
        }
    }

    private void Begin()
    {
        if (items.Count == 0)
        {
            return;
        }

        BattleArrived head = items[0];
        if (head.View is not { } view)
        {
            items.RemoveAt(0);
            if (head.Notice is { Ended: true })
            {
                hooks.Close();
            }

            return;
        }

        switch (BattleOpening.Decide(Input(view)))
        {
            case BattleOpeningStep.Begin:
                loading.Begin(view);
                break;
            case BattleOpeningStep.Drop:
                // The battle never opened, so its updates go through its end and its turn still plays.
                DropThroughEnd(null);
                break;
            default:
                break;
        }
    }

    private void FinishOpen()
    {
        SceneContent? content = loading.Finish();
        BattleView first = items[0].View!;
        BattleMap? map = null;
        try
        {
            if (content is null)
            {
                throw new InvalidOperationException("The battle scene was not made.");
            }

            map = new BattleMap { Name = "Battle" };
            parts.Parent.AddChild(map);
            map.Build(content, parts.World.Bands, 0.0);
            items.RemoveAt(0);
            hooks.Enter(map, first);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            GameLog.Error(exception, "The battle {0} could not be shown", first.Id);
            hooks.Abort(map);
            parts.Chrome.Toast("The battle could not be shown.");
            loading.RestoreCamera();
            Failed = true;
            hooks.Exit();
        }
    }

    private void AbandonLoad()
    {
        // Drop the updates of the battle that was loading, through its end, and keep a next battle's, because the host waits for it.
        string? loadingId = loading.BattleId;
        loading.Abandon();
        DropThroughEnd(loadingId);
    }

    private void DropThroughEnd(string? loadingId)
    {
        int cut = 0;
        while (cut < items.Count && !(items[cut].View is { } next && next.Id != (loadingId ?? items[0].View?.Id)))
        {
            cut++;
            if (items[cut - 1].Notice is { Ended: true })
            {
                break;
            }
        }

        items.RemoveRange(0, cut);
        hooks.Close();
    }
}
