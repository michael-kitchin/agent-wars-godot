using System.Collections.Immutable;
using System.Diagnostics;
using AgentWars.Core.Edits;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>What the build timing trial works with.</summary>
/// <remarks>
/// <para>Purpose: Keeps the trial's inputs together.</para>
/// <para>When to use: Given to a <see cref="BuildTimeTrial"/> when it is made.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record BuildTimeTrialParts
{
    /// <summary>The match on screen.</summary>
    public required PlayedMatch Played { get; init; }

    /// <summary>The file for the report.</summary>
    public required string File { get; init; }

    /// <summary>The picture of the Build tab's footer to save after the last run, or null.</summary>
    public string? Screenshot { get; init; }
}

/// <summary>Times a build edit of many hexes, as a player makes it, and writes the times.</summary>
/// <remarks>
/// <para>Purpose: The <c>buildtime=</c> option. It waits until the loaded match is drawn and every AI seat is Ready, opens the Build tab, and several times presses Select All and then Edit Selected. It times each run from the press to the frame after the one that showed the last view that answers it.</para>
/// <para>When to use: Added to the client below the match, after it, so that the match has shown a frame's views before this node looks.</para>
/// <para>Expected outcome: A JSON file of <see cref="BuildTimeReport"/>, and the program ends with 0, or with 1 and a <c>refusal</c> when a run cannot be made or hangs. With a picture asked for, the last step is a <see cref="MapScreenshot"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BuildTimeTrial : Node
{
    // These only catch a hang.
    private const double RunLimitSeconds = 120;
    private const double WaitLimitSeconds = 300;

    private enum Step
    {
        Wait,
        SelectAll,
        PressEdit,
        Running,
        Stopping,
    }

    private readonly BuildTimeTrialParts _parts;
    private readonly ImmutableArray<BuildTimeRun>.Builder _runs = ImmutableArray.CreateBuilder<BuildTimeRun>();
    private readonly Stopwatch _clock = new();
    private readonly Stopwatch _limit = Stopwatch.StartNew();
    private Step _step = Step.Wait;
    private bool _tabOpen;
    private double? _firstEdit;
    private int _shown;
    private int _skipped;
    private int _edits;
    private int _requests;

    public BuildTimeTrial(BuildTimeTrialParts parts)
    {
        _parts = parts;
        Name = nameof(BuildTimeTrial);
    }

    /// <summary>Moves the trial on by one frame.</summary>
    /// <remarks>
    /// <para>Purpose: Each press waits for the frame before it to have been drawn.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: One step of the trial, or the end of it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        double limit = _step == Step.Wait ? WaitLimitSeconds : RunLimitSeconds;
        if (_limit.Elapsed.TotalSeconds > limit)
        {
            Finish(_step == Step.Wait
                ? $"The match was not ready for the trial within {limit:0} seconds."
                : $"Run {_runs.Count + 1} did not end within {limit:0} seconds.");
            return;
        }

        if (_parts.Played.Chrome is not { } chrome || _parts.Played.Runner is not { } runner)
        {
            return;
        }

        switch (_step)
        {
            case Step.Wait:
                if (!IsReadyToRun(chrome, runner))
                {
                    return;
                }

                if (!_tabOpen)
                {
                    chrome.Console.Open(ConsoleTab.Build);
                    chrome.Events.EditChosen += OnEdit;
                    chrome.Events.EditsChosen += OnEdits;
                    _tabOpen = true;
                    return;
                }

                Next(Step.SelectAll);
                return;
            case Step.SelectAll:
                if (!chrome.Console.Build.PressSelectAll())
                {
                    Finish(_runs.Count == 0 ? "No build hex is listed." : "Select All could not be pressed.");
                    return;
                }

                _step = Step.PressEdit;
                return;
            case Step.PressEdit:
                _shown = runner.Shown;
                _skipped = runner.Skipped;
                _edits = chrome.Events.EditsRaised;
                _requests = chrome.Events.RequestsRaised;
                _firstEdit = null;
                _clock.Restart();
                if (!chrome.Console.Build.PressEditSelected())
                {
                    Finish("Edit Selected could not be pressed.");
                    return;
                }

                _step = Step.Running;
                return;
            case Step.Running:
                if (Answered(chrome, runner))
                {
                    _step = Step.Stopping;
                }

                return;
            case Step.Stopping:
                Record(chrome, runner);
                if (_runs.Count < BuildTimeReport.RunCount)
                {
                    Next(Step.SelectAll);
                    return;
                }

                Finish(null);
                return;
        }
    }

    // The match is drawn and at rest, and every AI seat has committed, whose commit sends a view of its own.
    private bool IsReadyToRun(MatchChrome chrome, PlaybackRunner runner) =>
        _parts.Played.IsDrawn
        && !runner.Busy
        && !chrome.Playing
        && runner.LastShown is { } view
        && view.Seats.All(seat => seat.Kind != SeatKind.Ai || seat.Phase == SeatPhase.Ready);

    // The host answers each accepted or partly applied request with one view.
    private bool Answered(MatchChrome chrome, PlaybackRunner runner) =>
        chrome.Builds.IsOpen
        && chrome.Events.EditsRaised > _edits
        && runner.Shown - _shown + (runner.Skipped - _skipped) >= chrome.Events.RequestsRaised - _requests
        && !runner.Busy;

    private void Record(MatchChrome chrome, PlaybackRunner runner)
    {
        _clock.Stop();
        double total = _clock.Elapsed.TotalMilliseconds;
        _runs.Add(new BuildTimeRun
        {
            PressToLastViewMs = total,
            FirstEditToLastViewMs = total - (_firstEdit ?? total),
            Edits = chrome.Events.EditsRaised - _edits,
            Requests = chrome.Events.RequestsRaised - _requests,
            ViewsShown = runner.Shown - _shown,
            ViewsSkipped = runner.Skipped - _skipped,
        });
    }

    private void Next(Step step)
    {
        _step = step;
        _limit.Restart();
    }

    private void OnEdit(SeatEdit edit, int turn) => _firstEdit ??= _clock.Elapsed.TotalMilliseconds;

    private void OnEdits(ImmutableArray<SeatEdit> edits, int turn) => _firstEdit ??= _clock.Elapsed.TotalMilliseconds;

    private void Finish(string? refusal)
    {
        SetProcess(false);
        if (_parts.Played.Chrome is { } chrome)
        {
            chrome.Events.EditChosen -= OnEdit;
            chrome.Events.EditsChosen -= OnEdits;
        }

        int code = refusal is null ? 0 : 1;
        try
        {
            File.WriteAllText(_parts.File, new BuildTimeReport(_runs.ToImmutable(), refusal).ToJson());
            GameLog.Info("Build time written to {0}: {1} runs", _parts.File, _runs.Count);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GameLog.Error(exception, "The build time could not be written to {0}", _parts.File);
            code = 1;
        }

        if (refusal is not null)
        {
            GameLog.Error(new InvalidOperationException(refusal), "The build timing trial stopped short");
        }

        if (code == 0 && _parts.Screenshot is { } picture && _parts.Played.Chrome is { } shown)
        {
            shown.Console.Build.PressSelectAll();
            GetParent().AddChild(new MapScreenshot { Path = picture, IsReady = () => true });
            return;
        }

        ProgramExit.Quit(this, code);
    }
}
