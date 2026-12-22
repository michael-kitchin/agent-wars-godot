using AgentWars.Godot.Chrome;
using AgentWars.Host.Clients;
using AgentWars.Presentation.Network;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>What happens on the screen after a match between computers ends.</summary>
/// <remarks>
/// <para>Purpose: Shows the strip below the result, asks the hosted game for New match, and when the host opens the next lobby, frees the match screen and gives its session back to the lobby without closing it.</para>
/// <para>When to use: One for the client. Call <see cref="Attach"/> for each match screen that is built.</para>
/// <para>Expected outcome: A solo match is left alone. In a network match the players go from the result to the next lobby with the same connections.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class NetworkResultFlow
{
    /// <summary>The strip below the result.</summary>
    private readonly NetworkResultStrip _strip;

    /// <summary>The join flow, which reads the lobby from the returned session.</summary>
    private readonly JoinFlow _join;

    /// <summary>The new-game screen, which showed the result.</summary>
    private readonly LobbyScreen _lobby;

    /// <summary>Forgets the match screen in the client.</summary>
    private readonly Action _forgetMatch;

    /// <summary>The session whose New match is pressed, while a result shows.</summary>
    private HostingMatchSession? _hosting;

    /// <summary>Makes the flow and adds its strip to the interface.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the parts that the flow needs and draws nothing until a network match ends.</para>
    /// <para>When to use: When the client is built.</para>
    /// <para>Expected outcome: A flow that follows the strip, which stays hidden until a network match ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="strip">The strip, already in the interface.</param>
    /// <param name="join">The join flow.</param>
    /// <param name="lobby">The new-game screen.</param>
    /// <param name="forgetMatch">Lets the client drop its reference to the match screen.</param>
    public NetworkResultFlow(NetworkResultStrip strip, JoinFlow join, LobbyScreen lobby, Action forgetMatch)
    {
        _strip = strip;
        _join = join;
        _lobby = lobby;
        _forgetMatch = forgetMatch;
        _strip.BarChanged += bar => _lobby.SetResultOnly(!NetworkResultBar.OffersSoloSetup(bar));
        _strip.NewMatchPressed += () =>
        {
            _strip.Busy();
            _hosting?.NewMatch();
        };
    }

    /// <summary>Follows a match screen that was just built.</summary>
    /// <remarks>
    /// <para>Purpose: Hooks the result and the reopened lobby of a match between computers. A match of this process alone is left alone.</para>
    /// <para>When to use: After the match screen is added to the tree.</para>
    /// <para>Expected outcome: The strip shows with the result, and the lobby comes back when the host opens it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="played">The match screen.</param>
    /// <param name="session">The match's session.</param>
    public void Attach(PlayedMatch played, IMatchSession session)
    {
        bool isHost = session is HostingMatchSession;
        if (!isHost && session is not JoinedMatchSession)
        {
            return;
        }

        _strip.Clear();
        played.ResultReady += _ =>
        {
            _hosting = session as HostingMatchSession;
            _strip.Source = () => GodotObject.IsInstanceValid(played) ? NetworkResultBar.Of(true, isHost, played.EndCause) : null;
            _strip.Aside = () => GodotObject.IsInstanceValid(played) && played.ReplayOn && !_lobby.Visible;
            _lobby.MoveToFront();
            _strip.MoveToFront();
        };
        played.HandedBack += first =>
        {
            if (played.TakeSession() is not { } taken)
            {
                return;
            }

            taken.PushBack([first]);
            _join.ReturnedSession = taken;
            _strip.Clear();
            _lobby.SetOverMatch(false);
            _lobby.Visible = false;
            played.QueueFree();
            _forgetMatch();
        };
    }
}
