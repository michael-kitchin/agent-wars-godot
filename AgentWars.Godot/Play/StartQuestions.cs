using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Lobby;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Asks what must be asked before a match starts.</summary>
/// <remarks>
/// <para>Purpose: Start may need two answers: whether to start with sides that have no model or key, and whether to end the match that is running. One dialog asks them one after the other.</para>
/// <para>When to use: When Start is pressed on the new-game screen.</para>
/// <para>Expected outcome: The match begins only after every question needed was confirmed. Cancel asks nothing more.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class StartQuestions : IDisposable
{
    /// <summary>The heading of the question about ending a running match.</summary>
    private const string StartOverHeading = "Start a new game?";

    /// <summary>The text of the question about ending a running match.</summary>
    private const string StartOverCopy = "The match that is running ends and cannot be opened again in this version.";

    /// <summary>The dialog that asks the questions.</summary>
    private readonly ConfirmDialog _dialog = new();

    /// <summary>Starts the match once the questions are answered.</summary>
    private readonly Action<LobbyModel> _begin;

    /// <summary>The lobby model that waits for the answers.</summary>
    private LobbyModel? _pending;

    /// <summary>Whether a match is running now.</summary>
    private bool _running;

    /// <summary>Whether the question about models has been answered.</summary>
    private bool _modelsAnswered;

    /// <summary>Makes the questions and puts their dialog in a parent.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog must be in the tree to show.</para>
    /// <para>When to use: When the client builds its screens.</para>
    /// <para>Expected outcome: A hidden dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parent">The control that holds the dialog.</param>
    /// <param name="begin">Starts the match when every question is answered.</param>
    public StartQuestions(Control parent, Action<LobbyModel> begin)
    {
        ArgumentNullException.ThrowIfNull(parent);
        _begin = begin;
        parent.AddChild(_dialog);
        _dialog.Confirmed += () =>
        {
            if (_pending is not null)
            {
                _modelsAnswered = true;
                Next();
            }
        };
    }

    /// <summary>Starts asking.</summary>
    /// <remarks>
    /// <para>Purpose: Asks about the sides without a model first, then about the running match, and begins when none is left.</para>
    /// <para>When to use: When Start is pressed.</para>
    /// <para>Expected outcome: A dialog, or the match begins at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The choices.</param>
    /// <param name="matchRunning">Whether a match is running.</param>
    public void Ask(LobbyModel model, bool matchRunning)
    {
        _pending = model;
        _running = matchRunning;
        _modelsAnswered = false;
        Next();
    }

    /// <summary>Frees the dialog.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog is a node and is freed with the client.</para>
    /// <para>When to use: When the client exits.</para>
    /// <para>Expected outcome: The dialog is queued for freeing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => _dialog.QueueFree();

    /// <summary>Asks the next question, or begins.</summary>
    /// <remarks>
    /// <para>Purpose: Steps through the questions in order.</para>
    /// <para>When to use: At the start and after each confirmation.</para>
    /// <para>Expected outcome: A dialog, or the match begins.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Next()
    {
        LobbyModel model = _pending!;
        if (!_modelsAnswered && StartQuestion.For(model) is { } question)
        {
            _dialog.Ask(question.Heading, question.Copy, question.Confirm);
        }
        else if (_running)
        {
            _running = false;
            _dialog.Ask(StartOverHeading, StartOverCopy, "Start new game");
        }
        else
        {
            _pending = null;
            _begin(model);
            return;
        }

        _dialog.GetParent().MoveChild(_dialog, -1);
    }
}
