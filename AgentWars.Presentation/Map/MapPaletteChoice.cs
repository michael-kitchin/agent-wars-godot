namespace AgentWars.Presentation.Map;

/// <summary>Holds the map palette that the program draws with, chosen once.</summary>
/// <remarks>
/// <para>Purpose: The map's statics read one palette, and the shaders get their colors when a terrain is built, so the palette is chosen once, at the start, from the <c>palette=</c> launch option, and never changes while the program runs.</para>
/// <para>When to use: The program uses <see cref="Process"/>. A test makes its own instance and never touches <see cref="Process"/>.</para>
/// <para>Expected outcome: <see cref="Palette"/> gives <see cref="MapPalettes.Current"/> until a choice is made. Once a palette has been read or chosen, a different one cannot be chosen.</para>
/// <para>Exceptions: <see cref="Choose"/> throws an invalid operation exception for a different palette after the first read or choice.</para>
/// </remarks>
public sealed class MapPaletteChoice
{
    /// <summary>The lock that keeps the choice and the first read in order.</summary>
    private readonly object _gate = new();

    /// <summary>The palette that was chosen or first read, or null before either.</summary>
    private MapPalette? _fixed;

    /// <summary>The holder that the program uses.</summary>
    /// <remarks>
    /// <para>Purpose: The one instance that the map's statics read.</para>
    /// <para>When to use: By the statics and by the client's start. Tests do not use it.</para>
    /// <para>Expected outcome: One instance for the process.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MapPaletteChoice Process { get; } = new();

    /// <summary>The palette in force.</summary>
    /// <remarks>
    /// <para>Purpose: What every reader draws with.</para>
    /// <para>When to use: Whenever a palette color is read.</para>
    /// <para>Expected outcome: The chosen palette, or <see cref="MapPalettes.Current"/> before a choice. The first read fixes the answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapPalette Palette
    {
        get
        {
            if (Volatile.Read(ref _fixed) is { } known)
            {
                return known;
            }

            lock (_gate)
            {
                return _fixed ??= MapPalettes.Current;
            }
        }
    }

    /// <summary>Chooses the palette.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client's start pick the palette before anything is drawn.</para>
    /// <para>When to use: Once, before any map, preview or minimap is drawn.</para>
    /// <para>Expected outcome: The palette is in force from now on. The same palette again is accepted.</para>
    /// <para>Exceptions: An argument null exception for no palette, and an invalid operation exception for a different one after the first read or choice.</para>
    /// </remarks>
    /// <param name="palette">The palette.</param>
    public void Choose(MapPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        lock (_gate)
        {
            if (_fixed is not null && !ReferenceEquals(_fixed, palette))
            {
                throw new InvalidOperationException("The map palette was already chosen or read, and it cannot change while the program runs.");
            }

            _fixed = palette;
        }
    }
}
