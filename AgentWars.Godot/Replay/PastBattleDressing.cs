using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Battles;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Godot.Replay;

/// <summary>The header, the hex tips and the weather of a past battle's scene.</summary>
/// <remarks>
/// <para>Purpose: Keeps what goes around the scene out of <see cref="PastBattleStage"/>. It shows what a watched battle shows: the header with the beat and no Exit button, and tips with no order lines.</para>
/// <para>When to use: One for each stage.</para>
/// <para>Expected outcome: The header and the tip source of the past battle are on screen between <see cref="Enter"/> and <see cref="Leave"/>, and what was there before comes back.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="parts">What the stage works with.</param>
internal sealed class PastBattleDressing(PastBattleStageParts parts) : IDisposable
{
    /// <summary>Takes and gives back the screen.</summary>
    private readonly BattleScreen _screen = new(parts.Loading.World, parts.Chrome, parts.Settings);

    /// <summary>The top bar's contents while a past battle is on screen.</summary>
    private readonly BattleHeader _header = new();

    /// <summary>The model that the header shows now.</summary>
    private BattleHeaderModel? _shown;

    /// <summary>The hex tips of the scene on screen.</summary>
    private BattleWatchTips? _tips;

    /// <summary>The tip source that was there before.</summary>
    private IHexTipSource? _before;

    /// <summary>Puts a scene on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The scene takes the world map's place, and the tips follow it.</para>
    /// <para>When to use: When the scene is built and added to the tree. A scene that is on screen already must have left.</para>
    /// <para>Expected outcome: The battle draws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The scene.</param>
    public void Enter(BattleMap map)
    {
        _shown = null;
        _screen.Take(map, _header);
        _header.SetExit(false, false);
        _tips = new BattleWatchTips(map, parts.Loading.Map, () => parts.Chrome.PopupOpen);
        if (parts.Tips is { } layer)
        {
            _before = layer.Hex;
            layer.Hex = _tips;
        }
    }

    /// <summary>Dresses the scene for a view.</summary>
    /// <remarks>
    /// <para>Purpose: The header, the tips, the weather, the season and the lights follow the view.</para>
    /// <para>When to use: After the scene shows the view.</para>
    /// <para>Expected outcome: The header reads the view's beat, with "Tactical resolution" while it plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The scene.</param>
    /// <param name="view">The view shown.</param>
    /// <param name="world">The world around it.</param>
    /// <param name="playing">Whether the beat that leads on plays.</param>
    public void Show(BattleMap map, BattleView view, StageWorld world, bool playing)
    {
        StageSeats seats = parts.Seats();
        BattleScreen.Dress(map, parts.Loading.Map, world.View, view);
        if (_tips is not null)
        {
            _tips.IdentityOf = new UnitBonusTips(parts.Loading.Map, world.View, world.Births).FactsForSubUnit;
            _tips.Playing = playing;
            SeatId side = seats.Viewer ?? view.Lead.Seat ?? view.Opposing.Seat ?? new SeatId(1);
            _tips.Show(BattlePlanning.From(parts.Loading.Map, world.View, view, world.Births, side));
        }

        bool party = BattleParty.Of(view, seats.Viewer, seats.Observing);
        var moment = new BattleMoment(playing, view.Beat, BattleViewer.Watches(seats.Observing, seats.Viewer, view));
        BattleHeaderModel model = BattleHeaderModel.Create(BattleHeaderFacts.Of(parts.Loading.Map, world.View, view, moment, party ? seats.Viewer : null));
        if (model != _shown)
        {
            _shown = model;
            _header.Show(model);
        }
    }

    /// <summary>Takes the past battle off the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The world map, its tips, its top bar and its season come back.</para>
    /// <para>When to use: Before the scene is freed.</para>
    /// <para>Expected outcome: The world map runs again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Leave()
    {
        DropTips();
        _screen.GiveBack();
        parts.Loading.World.RestoreSeason();
    }

    /// <summary>Lets go of what outlives the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The settings and the tip layer outlive a match.</para>
    /// <para>When to use: When the owner goes away.</para>
    /// <para>Expected outcome: No handler and no tip source of the stage stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        _screen.StopFollowing();
        DropTips();
        if (global::Godot.GodotObject.IsInstanceValid(_header) && _header.GetParent() is null)
        {
            _header.Free();
        }
    }

    /// <summary>Gives the tip layer the source that was there.</summary>
    private void DropTips()
    {
        if (parts.Tips is { } layer && global::Godot.GodotObject.IsInstanceValid(layer) && _tips is not null && ReferenceEquals(layer.Hex, _tips))
        {
            layer.Hex = _before;
        }

        _tips = null;
        _before = null;
    }
}
