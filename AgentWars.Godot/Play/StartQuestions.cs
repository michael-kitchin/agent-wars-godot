using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Lobby;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Asks what must be asked before a match starts.</summary>
/// <remarks>
/// <para>Purpose: Start may need one answer: whether to start with sides that have no model or key. A running match is not asked about, because it is saved and loads again.</para>
/// <para>When to use: When Start is pressed on the new-game screen.</para>
/// <para>Expected outcome: The match begins only after every question needed was confirmed. Cancel asks nothing more.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class StartQuestions : IDisposable
{
    /// <summary>The dialog that asks the questions.</summary>
    private readonly ConfirmDialog _dialog = new();

    /// <summary>Starts the match once the questions are answered.</summary>
    private readonly Action<LobbyModel> _begin;

    /// <summary>The lobby model that waits for the answers.</summary>
    private LobbyModel? _pending;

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
    /// <para>Purpose: Asks about the sides without a model, and begins when that is answered or not needed.</para>
    /// <para>When to use: When Start is pressed.</para>
    /// <para>Expected outcome: A dialog, or the match begins at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The choices.</param>
    public void Ask(LobbyModel model)
    {
        _pending = model;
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
        else
        {
            _pending = null;
            _begin(model);
            return;
        }

        _dialog.GetParent().MoveChild(_dialog, -1);
    }
}
