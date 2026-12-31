using Godot;

namespace AgentWars.Godot;

/// <summary>Loads a resource once and keeps its C# object for the life of the program.</summary>
/// <remarks>
/// <para>Purpose: Each <see cref="GD.Load{T}(string)"/> of a cached resource gives a C# object that the garbage collector may finalize while Godot still uses the resource. Godot 4's C# bindings can then fail to swap or clear the object's handle and log "Handle is not initialized" (godotengine/godot#112067). One object for each path, held here, is never finalized, so the race cannot happen. A resource that is made in code has the same flaw while it is handed to Godot, and goes through <see cref="HeldCalls"/> or is held with <see cref="GC.KeepAlive"/>.</para>
/// <para>When to use: For every resource that the client loads more than once, such as unit pictures, flags, marks and shaders.</para>
/// <para>Expected outcome: The same object for the same path and type. Only the main thread calls it.</para>
/// <para>Exceptions: None. A path that does not load gives what <see cref="GD.Load{T}(string)"/> gives, and is not kept.</para>
/// </remarks>
internal static class KeptResources
{
    /// <summary>The objects loaded so far, by path.</summary>
    private static readonly Dictionary<string, Resource> Loaded = new(StringComparer.Ordinal);

    /// <summary>Gives the kept object of a resource, loading it the first time.</summary>
    /// <typeparam name="T">The resource's type.</typeparam>
    /// <param name="path">The resource's path.</param>
    public static T Load<T>(string path)
        where T : Resource
    {
        if (Loaded.TryGetValue(path, out Resource? kept) && kept is T typed)
        {
            return typed;
        }

        T made = GD.Load<T>(path);
        if (made is not null)
        {
            Loaded[path] = made;
        }

        return made!;
    }
}
