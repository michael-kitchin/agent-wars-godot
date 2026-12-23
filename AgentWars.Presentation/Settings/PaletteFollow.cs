using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Settings;

/// <summary>Decides when a change of the saved preferences asks for another map palette.</summary>
/// <remarks>
/// <para>Purpose: Without a <c>palette=</c> launch option the palette follows the Map palette setting. With one, the option wins at the start, and only a later change of the setting's own name may replace it, never the name that was saved at the start and never another preference's change.</para>
/// <para>When to use: The client makes one at the start and asks it about every preference change.</para>
/// <para>Expected outcome: <see cref="Next"/> gives the palette to request, or null for no request.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="launchNamed">Whether a <c>palette=</c> launch option named the palette for this run.</param>
/// <param name="savedName">The palette name that the preferences held at the start.</param>
public sealed class PaletteFollow(bool launchNamed, string savedName)
{
    /// <summary>The setting's name as last seen.</summary>
    private string _lastName = savedName;

    /// <summary>Gives the palette to request after the preferences changed or were read.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for the start and for every later change.</para>
    /// <para>When to use: Once at the start with the first preferences, and after each change.</para>
    /// <para>Expected outcome: Without a launch option, the named palette every time, because the holder ignores a repeat. With one, null until the setting's name differs from the last one seen, and then the named palette.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="preferences">The preferences.</param>
    public MapPalette? Next(ClientPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        bool renamed = !string.Equals(preferences.PaletteName, _lastName, StringComparison.Ordinal);
        _lastName = preferences.PaletteName;
        if (launchNamed && !renamed)
        {
            return null;
        }

        MapPalettes.TryFind(preferences.PaletteName, out MapPalette palette);
        return palette;
    }
}
