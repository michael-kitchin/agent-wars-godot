using AgentWars.Presentation.Settings;

namespace AgentWars.Godot.Play;

/// <summary>Ties the map of a match to this computer's preferences, the relief choice and the console's width.</summary>
/// <remarks>
/// <para>Purpose: Keeps the settings wiring of a played match in one place: the camera follows the preferences, the relief dialog changes the map's relief, the map centers beside the console, and the scale bar reads the map.</para>
/// <para>When to use: Made once when a match is shown, and disposed when the match leaves the tree.</para>
/// <para>Expected outcome: A preference change reaches the camera, and a relief choice reaches the map and, unless the launch options gave one, the saved preferences.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MatchMapSettings : IDisposable
{
    /// <summary>The settings this class subscribed to.</summary>
    private readonly ClientSettings _settings;

    /// <summary>The handler to remove again.</summary>
    private readonly Action<ClientPreferences> _apply;

    /// <summary>Wires the map and the chrome.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the preferences once and keeps them applied.</para>
    /// <para>When to use: In the match's <c>_Ready</c>, after the map and the chrome exist.</para>
    /// <para>Expected outcome: The relief dialog, the view shift, the layer modes and the scale bar are connected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    /// <param name="chrome">The match's chrome.</param>
    /// <param name="settings">This computer's settings.</param>
    /// <param name="reliefGiven">Whether the launch options named a relief, which then wins over a saved choice.</param>
    public MatchMapSettings(MatchMap map, MatchChrome chrome, ClientSettings settings, bool reliefGiven)
    {
        _settings = settings;
        chrome.Options.Dialog.ReliefChosen += relief =>
        {
            map.SetRelief(relief);
            if (!reliefGiven)
            {
                settings.Save(relief);
            }
        };
        PreferenceEffects.Apply(map.Rig, settings.Current);
        _apply = preferences => PreferenceEffects.Apply(map.Rig, preferences);
        settings.Changed += _apply;
        map.ViewShift = () => (chrome.Size.X - chrome.ConsoleLeft()) / 2f;
        chrome.Minimap.Attach(map.Surface, map.Footprint);
        map.Inspection.Modes = settings.MapModes;
        // The closures keep their own references: the match drops its fields when it leaves the tree, while the freed chrome still draws one more frame.
        chrome.ScaleBar.Attach(() => map.MetersPerPixel(chrome.Size.Y), chrome.ConsoleLeft);
    }

    /// <summary>Stops following the preferences.</summary>
    /// <remarks>
    /// <para>Purpose: A match that left the tree must not receive preference changes.</para>
    /// <para>When to use: When the match leaves the tree.</para>
    /// <para>Expected outcome: The handler is removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => _settings.Changed -= _apply;
}
