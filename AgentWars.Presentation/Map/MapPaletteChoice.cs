namespace AgentWars.Presentation.Map;

/// <summary>Holds the map palette that the program draws with, and the one the player asked for.</summary>
/// <remarks>
/// <para>Purpose: The map's statics read one palette. A palette that the player picks in Settings takes force at once and raises <see cref="Changed"/>, so every map on screen recolors. While a map, a battle or a preview loads on a worker, a pick is held back until the load ends, so a load never draws half in the old colors and half in the new.</para>
/// <para>When to use: The program uses <see cref="Process"/>. A test makes its own instance and never touches <see cref="Process"/>.</para>
/// <para>Expected outcome: <see cref="Palette"/> gives <see cref="MapPalettes.Default"/> until a palette has been applied. <see cref="Request"/> puts a different palette in force at once, or at the end of the loads that are running, and <see cref="Changed"/> follows each change once.</para>
/// <para>Exceptions: <see cref="Request"/> throws an argument null exception for no palette.</para>
/// </remarks>
public sealed class MapPaletteChoice
{
    /// <summary>Guards the fields below, because a load ends on a worker and a pick comes from the main thread.</summary>
    private readonly object _gate = new();

    /// <summary>The palette in force, or null before the first one.</summary>
    private MapPalette? _active;

    /// <summary>The palette to put in force at the next <see cref="Apply"/>, or null for the default.</summary>
    private MapPalette? _requested;

    /// <summary>How many loads are running now.</summary>
    private int _loads;

    /// <summary>The holder that the program uses.</summary>
    /// <remarks>
    /// <para>Purpose: The one instance that the map's statics read.</para>
    /// <para>When to use: By the statics, by the client's start and by each map load. Tests do not use it.</para>
    /// <para>Expected outcome: One instance for the process.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MapPaletteChoice Process { get; } = new();

    /// <summary>Raised after the palette in force changed, with the new palette.</summary>
    /// <remarks>
    /// <para>Purpose: Lets each map view recolor itself at once.</para>
    /// <para>When to use: A view subscribes while it is alive and unsubscribes when it is freed. The handler can run on any thread, so a view defers its work to the main thread.</para>
    /// <para>Expected outcome: Raised once for each change, never for a repeat of the palette in force.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<MapPalette>? Changed;

    /// <summary>The palette in force.</summary>
    /// <remarks>
    /// <para>Purpose: What every reader draws with.</para>
    /// <para>When to use: Whenever a palette color is read.</para>
    /// <para>Expected outcome: The applied palette, or <see cref="MapPalettes.Default"/> before one was applied. It changes only inside <see cref="Apply"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapPalette Palette => Volatile.Read(ref _active) ?? MapPalettes.Default;

    /// <summary>Whether a load is running, so that a pick is held back.</summary>
    public bool IsHolding
    {
        get
        {
            lock (_gate)
            {
                return _loads > 0;
            }
        }
    }

    /// <summary>Names the palette to draw with.</summary>
    /// <remarks>
    /// <para>Purpose: The Map palette setting and the <c>palette=</c> option say what the map looks like.</para>
    /// <para>When to use: When the client starts and when the setting changes.</para>
    /// <para>Expected outcome: A different palette is in force at once and <see cref="Changed"/> is raised, unless a load is running, when it waits for the end of the last load. The palette that is already in force changes nothing and raises nothing.</para>
    /// <para>Exceptions: An argument null exception for no palette.</para>
    /// </remarks>
    /// <param name="palette">The palette.</param>
    public void Request(MapPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        MapPalette next;
        bool changed;
        lock (_gate)
        {
            _requested = palette;

            // The check and the change share the lock, so a load that takes its hold on another thread never sees the palette change under it.
            if (_loads > 0)
            {
                return;
            }

            changed = SwapLocked(out next);
        }

        Raise(changed, next);
    }

    /// <summary>Puts the requested palette in force.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a request take force. <see cref="Request"/> calls it unless a load is running, and the end of the last load calls it.</para>
    /// <para>When to use: At the start, for a palette that a launch option named. Otherwise the holder calls it.</para>
    /// <para>Expected outcome: <see cref="Palette"/> is the requested palette, or the default when none was requested, and <see cref="Changed"/> is raised when that changed the palette in force. It returns true in that case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Apply()
    {
        MapPalette next;
        bool changed;
        lock (_gate)
        {
            changed = SwapLocked(out next);
        }

        Raise(changed, next);
        return changed;
    }

    /// <summary>Puts the requested palette in force, inside the lock.</summary>
    /// <param name="next">The palette now in force.</param>
    /// <returns>Whether that changed the palette in force.</returns>
    private bool SwapLocked(out MapPalette next)
    {
        next = _requested ?? MapPalettes.Default;
        MapPalette? before = _active;
        _active = next;
        return !ReferenceEquals(before ?? MapPalettes.Default, next);
    }

    /// <summary>Raises <see cref="Changed"/> outside the lock, when the palette changed.</summary>
    /// <param name="changed">Whether the palette in force changed.</param>
    /// <param name="next">The palette now in force.</param>
    private void Raise(bool changed, MapPalette next)
    {
        if (changed)
        {
            Changed?.Invoke(next);
        }
    }

    /// <summary>Marks the start of a load that reads the palette on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: A palette that changed in the middle of a load would leave it half in each. While the returned scope lives, <see cref="Request"/> only remembers the pick.</para>
    /// <para>When to use: Around a map, battle or preview load. Dispose the scope when the load ends, on success, failure or cancellation.</para>
    /// <para>Expected outcome: When the last scope is disposed, a held pick takes force and <see cref="Changed"/> is raised once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IDisposable HoldForLoad()
    {
        lock (_gate)
        {
            _loads++;
        }

        return new Hold(this);
    }

    /// <summary>Ends one load's hold, and applies the held pick when it was the last.</summary>
    private void Release()
    {
        MapPalette next;
        bool changed;
        lock (_gate)
        {
            _loads--;
            if (_loads > 0)
            {
                return;
            }

            changed = SwapLocked(out next);
        }

        Raise(changed, next);
    }

    /// <summary>The scope of one load, which ends its hold once.</summary>
    private sealed class Hold(MapPaletteChoice owner) : IDisposable
    {
        /// <summary>Whether the hold has ended.</summary>
        private int _ended;

        /// <summary>Ends the hold, once.</summary>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _ended, 1) == 0)
            {
                owner.Release();
            }
        }
    }
}
