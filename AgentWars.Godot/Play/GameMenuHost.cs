using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Players;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Joins the game menu to what a match can do.</summary>
/// <remarks>
/// <para>Purpose: New game opens the new-game screen over the match, which goes on until a start replaces it. Leave match ends the match and leads to the new-game screen, and Quit closes the program. In solo play they ask nothing, because the match is saved and loads again. In a match between computers they ask first, because others are involved.</para>
/// <para>When to use: Once for a played match.</para>
/// <para>Expected outcome: The menu works under the top bar's button.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class GameMenuHost : Node
{
    /// <summary>The dialog that asks.</summary>
    private readonly ConfirmDialog _confirm = new();

    /// <summary>The menu.</summary>
    private readonly GameMenu _menu;

    /// <summary>What the open question does when it is confirmed.</summary>
    private Action? _pending;

    /// <summary>Tells whether the match still runs.</summary>
    private readonly Func<bool> _runs;

    /// <summary>Called to end the match and show the new-game screen.</summary>
    private readonly Action _leave;

    /// <summary>Called to close the program.</summary>
    private readonly Action _quit;

    /// <summary>Called to open the new-game screen over the match.</summary>
    private readonly Action _newGame;

    /// <summary>Tells whether the new-game screen is open.</summary>
    private readonly Func<bool> _newGameOpen;

    /// <summary>Opens the charts from the Charts entry, and tells the entry whether they may open.</summary>
    private readonly ChartsHost _charts;

    /// <summary>The tick of "Offer tactical battles", or null before the match has it.</summary>
    /// <remarks>
    /// <para>Purpose: The menu entry shows and flips it.</para>
    /// <para>When to use: Set once, right after the menu is made.</para>
    /// <para>Expected outcome: The entry works while the tick is available.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleOfferSwitch? Offer { get; init; }

    /// <summary>The file entries of the menu, or null before the match has them.</summary>
    /// <remarks>
    /// <para>Purpose: Decides Save game and runs it.</para>
    /// <para>When to use: Set once by the played match.</para>
    /// <para>Expected outcome: Without it, Save game, Load game and Playback stay disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchFileMenu? Files { get; init; }

    /// <summary>Tells which leave and quit questions to ask, which a match between computers changes.</summary>
    /// <remarks>
    /// <para>Purpose: A guest keeps its seat, and a host with guests ends the match for them.</para>
    /// <para>When to use: Set once by the played match.</para>
    /// <para>Expected outcome: Solo when left unset, which asks nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<LeaveKind> Kind { get; init; } = () => LeaveKind.Solo;

    /// <summary>Puts the menu and its dialog into the chrome.</summary>
    /// <remarks>
    /// <para>Purpose: The menu and the dialog are children of the chrome, so they go when it goes.</para>
    /// <para>When to use: When the match's chrome is made.</para>
    /// <para>Expected outcome: A working menu.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chrome">The match's chrome.</param>
    /// <param name="runs">Tells whether the match still runs, and has no result.</param>
    /// <param name="leave">Ends the match and shows the new-game screen.</param>
    /// <param name="quit">Closes the program.</param>
    /// <param name="newGame">Opens the new-game screen over the match, and tells whether it is open.</param>
    /// <param name="charts">The charts, which the menu opens and which the open menu and its question keep from opening on C.</param>
    public GameMenuHost(MatchChrome chrome, Func<bool> runs, Action leave, Action quit, (Action Open, Func<bool> IsOpen) newGame, ChartsHost charts)
    {
        _charts = charts;
        _runs = runs;
        _leave = leave;
        _quit = quit;
        _newGame = newGame.Open;
        _newGameOpen = newGame.IsOpen;
        _menu = new GameMenu(chrome.Bar.MenuButton) { StateOf = () => new GameMenuState(_newGameOpen(), _charts.MayOpen, _charts.IsOpen) { OfferAvailable = Offer?.Available == true, OfferOn = Offer?.On == true, NetworkMatch = Kind() != LeaveKind.Solo, SaveLoad = Files?.SaveLoad(), Replay = Files?.ReplayFacts() } };
        Name = "GameMenuHost";
        chrome.AddChild(_menu);
        chrome.AddChild(_confirm);
        _charts.MenuOpen = () => _menu.IsOpen;
        _charts.ConfirmOpen = () => _confirm.Visible;
        _confirm.Confirmed += () =>
        {
            Action? act = _pending;
            _pending = null;
            act?.Invoke();
        };
        _menu.Chosen += action =>
        {
            switch (action)
            {
                case GameMenuAction.NewGame:
                    Files?.LeaveReplay();
                    _newGame();
                    break;
                case GameMenuAction.Charts:
                    _charts.Toggle();
                    break;
                case GameMenuAction.OfferBattles:
                    Offer?.Toggle();
                    break;
                case GameMenuAction.SaveGame:
                    Files?.Save();
                    break;
                case GameMenuAction.LoadGame:
                    Files?.Load();
                    break;
                case GameMenuAction.Playback:
                    Files?.Playback();
                    break;
                case GameMenuAction.HowToPlay:
                    GuideOpener.Open(chrome.Toast);
                    break;
                case GameMenuAction.LeaveMatch:
                    Ask(LeaveMatchText.Leave(Kind()), _leave);
                    break;
                case GameMenuAction.Quit:
                    Ask(LeaveMatchText.Quit(Kind()), _quit);
                    break;
                default:
                    break;
            }
        };
    }

    /// <summary>Asks first in a match between computers, and acts at once otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: Electron asks nothing, because its matches can be loaded again, and so can these. Only a match with other players asks.</para>
    /// <para>When to use: By the menu's choices.</para>
    /// <para>Expected outcome: The dialog opens, or the action runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The question, what happens and the confirming button's label.</param>
    /// <param name="act">What to do on confirm.</param>
    private void Ask(ConfirmText text, Action act)
    {
        if (!_runs() || !LeaveMatchText.Asks(Kind()))
        {
            act();
            return;
        }

        _pending = act;
        _confirm.Ask(text.Heading, text.Body, text.ConfirmLabel);
    }
}
