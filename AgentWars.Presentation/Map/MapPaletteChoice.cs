namespace AgentWars.Presentation.Map;

/// <summary>Holds the map palette that the program draws with, and the one the player asked for next.</summary>
/// <remarks>
/// <para>Purpose: The map's statics read one palette, and the shaders and caches take their colors when a map is loaded. So a palette that the player picks in Settings is only requested, and takes force when the next map loads, never while a match is on screen.</para>
/// <para>When to use: The program uses <see cref="Process"/>. A test makes its own instance and never touches <see cref="Process"/>.</para>
/// <para>Expected outcome: <see cref="Palette"/> gives <see cref="MapPalettes.Default"/> until a palette has been applied. <see cref="Request"/> names the palette for the next load and <see cref="Apply"/> puts it in force.</para>
/// <para>Exceptions: <see cref="Request"/> throws an argument null exception for no palette.</para>
/// </remarks>
public sealed class MapPaletteChoice
{
    /// <summary>The palette in force, or null before the first one.</summary>
    private MapPalette? _active;

    /// <summary>The palette to put in force at the next <see cref="Apply"/>, or null for the default.</summary>
    private MapPalette? _requested;

    /// <summary>The holder that the program uses.</summary>
    /// <remarks>
    /// <para>Purpose: The one instance that the map's statics read.</para>
    /// <para>When to use: By the statics, by the client's start and by each map load. Tests do not use it.</para>
    /// <para>Expected outcome: One instance for the process.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MapPaletteChoice Process { get; } = new();

    /// <summary>The palette in force.</summary>
    /// <remarks>
    /// <para>Purpose: What every reader draws with.</para>
    /// <para>When to use: Whenever a palette color is read.</para>
    /// <para>Expected outcome: The applied palette, or <see cref="MapPalettes.Default"/> before one was applied. It changes only inside <see cref="Apply"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapPalette Palette => Volatile.Read(ref _active) ?? MapPalettes.Default;

    /// <summary>Names the palette for the next map load.</summary>
    /// <remarks>
    /// <para>Purpose: The Map palette setting and the <c>palette=</c> option say what the next match should look like without changing what is on screen.</para>
    /// <para>When to use: When the client starts and when the setting changes.</para>
    /// <para>Expected outcome: <see cref="Palette"/> is unchanged until <see cref="Apply"/>.</para>
    /// <para>Exceptions: An argument null exception for no palette.</para>
    /// </remarks>
    /// <param name="palette">The palette.</param>
    public void Request(MapPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        Volatile.Write(ref _requested, palette);
    }

    /// <summary>Puts the requested palette in force.</summary>
    /// <remarks>
    /// <para>Purpose: A map load starts with the palette that the player asked for, and keeps it until the next load.</para>
    /// <para>When to use: When a strategic map starts to load, before anything is drawn from it. Never while a match is on screen.</para>
    /// <para>Expected outcome: <see cref="Palette"/> is the requested palette, or the default when none was requested. It returns true when that changed the palette in force.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Apply()
    {
        MapPalette next = Volatile.Read(ref _requested) ?? MapPalettes.Default;
        MapPalette? before = Interlocked.Exchange(ref _active, next);
        return !ReferenceEquals(before ?? MapPalettes.Default, next);
    }
}
