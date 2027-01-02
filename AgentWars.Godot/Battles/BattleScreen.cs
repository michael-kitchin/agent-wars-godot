using AgentWars.Core.Maps;
using AgentWars.Core.Views;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Settings;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Battles;

/// <summary>Puts a battle scene in the world map's place on screen, and takes it away again.</summary>
/// <remarks>
/// <para>Purpose: A live battle and a past one of the playback take the screen in the same way: the camera, the keys, the player's choices, the relief, the cover of the world map, the header, the markers and the scale bar.</para>
/// <para>When to use: One for each owner of a battle scene.</para>
/// <para>Expected outcome: <see cref="Take"/> makes the scene the visible one, and <see cref="GiveBack"/> gives all of it back to the world map. Freeing the scene stays with its owner.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="world">The world map.</param>
/// <param name="chrome">The interface over it.</param>
/// <param name="settings">The player's saved choices.</param>
internal sealed class BattleScreen(MatchMap world, MatchChrome chrome, ClientSettings settings)
{
    /// <summary>Applies a changed choice to the scene's camera.</summary>
    private Action<ClientPreferences>? _applyPreferences;

    /// <summary>Applies a changed relief to the scene.</summary>
    private Action<ReliefExaggeration>? _applyRelief;

    /// <summary>Makes a battle scene the one that the player sees and moves.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the world map, takes the camera, and hands the scene the keys, the preferences and the relief of the match.</para>
    /// <para>When to use: When the scene has been built and added to the tree.</para>
    /// <para>Expected outcome: The battle scene draws and answers the camera keys. The world map does nothing until <see cref="GiveBack"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The battle scene.</param>
    /// <param name="header">The top bar's contents for the battle.</param>
    public void Take(BattleMap map, BattleHeader header)
    {
        StopFollowing();
        map.ViewShift = world.ViewShift;
        map.Rig.KeysBlocked = world.Rig.KeysBlocked;
        PreferenceEffects.Apply(map.Rig, settings.Current);
        _applyPreferences = preferences => PreferenceEffects.Apply(map.Rig, preferences);
        settings.Changed += _applyPreferences;
        _applyRelief = map.SetRelief;
        chrome.Options.Dialog.ReliefChosen += _applyRelief;
        world.SetCovered(true);
        chrome.Bar.SetBattle(header);
        map.MakeCurrent();
        chrome.Markers.Visible = false;
        chrome.ScaleBar.Attach(() => map.MetersPerPixel(chrome.Size.Y), chrome.ConsoleLeft);
    }

    /// <summary>Gives the screen back to the world map.</summary>
    /// <remarks>
    /// <para>Purpose: The world map's camera becomes current before the battle's camera leaves the tree.</para>
    /// <para>When to use: Before the battle scene is freed.</para>
    /// <para>Expected outcome: The world map runs again, with its scale bar and markers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void GiveBack()
    {
        StopFollowing();
        Uncover();
    }

    /// <summary>Gives the screen to the world map while a battle scene stays as it is, to be taken again.</summary>
    /// <remarks>
    /// <para>Purpose: Playback sets a live battle aside and comes back to it.</para>
    /// <para>When to use: While the scene is hidden. <see cref="Take"/> brings it back.</para>
    /// <para>Expected outcome: The world map runs, and the scene still follows the player's choices.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Uncover()
    {
        world.SetCovered(false);
        chrome.Bar.SetBattle(null);
        chrome.Markers.Visible = true;
        chrome.ScaleBar.Attach(() => world.MetersPerPixel(chrome.Size.Y), chrome.ConsoleLeft);
    }

    /// <summary>Takes the scene's handlers off the settings and the relief choice.</summary>
    /// <remarks>
    /// <para>Purpose: The player's settings outlive the match, so a handler that stayed on them would reach a freed scene at the next change.</para>
    /// <para>When to use: When the owner goes away with a scene still on screen.</para>
    /// <para>Expected outcome: No handler stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void StopFollowing()
    {
        if (_applyPreferences is not null)
        {
            settings.Changed -= _applyPreferences;
            _applyPreferences = null;
        }

        if (_applyRelief is not null)
        {
            chrome.Options.Dialog.ReliefChosen -= _applyRelief;
            _applyRelief = null;
        }
    }

    /// <summary>Gives a battle scene the weather, the season and the lights of its world view.</summary>
    /// <remarks>
    /// <para>Purpose: A battle looks like its hex on its turn.</para>
    /// <para>When to use: Each time a battle view is shown.</para>
    /// <para>Expected outcome: The scene follows the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The battle scene.</param>
    /// <param name="gameMap">The map of the match.</param>
    /// <param name="strategic">The world view around the battle.</param>
    /// <param name="view">The battle view.</param>
    public static void Dress(BattleMap map, GameMap gameMap, MatchView strategic, BattleView view)
    {
        map.ShowWeather(ShownWeather.ForBattle(gameMap, strategic, view));
        // A match loaded in the middle of a battle has not drawn its world map, which would set the season.
        map.SetSeason(SeasonLight.ShareFor(gameMap, strategic));
        map.TintLights(strategic.Controllers.FirstOrDefault(control => control.Cell == view.Hex));
    }
}
