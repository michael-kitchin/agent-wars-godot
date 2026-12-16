using System.Collections.Concurrent;
using System.Collections.Immutable;

namespace AgentWars.Presentation.Symbols;

/// <summary>The raised meshes of the six unit symbols.</summary>
/// <remarks>
/// <para>Purpose: Reads each embedded SVG and builds its mesh once for each name and direction. The cache is thread safe, so the client may build the meshes on a worker before the first close view.</para>
/// <para>When to use: By the client's coin kit.</para>
/// <para>Expected outcome: The same <see cref="SymbolMeshData"/> object for the same name and direction.</para>
/// <para>Exceptions: <see cref="FormatException"/> or <see cref="InvalidOperationException"/> when a file is missing or not supported, which no build passes.</para>
/// </remarks>
public static class UnitSymbols
{
    /// <summary>The names of the six symbols: the unit types and the mixed pile.</summary>
    public static readonly ImmutableArray<string> Names = ["air", "armor", "infantry", "missile", "naval", "mixed"];

    /// <summary>The meshes built so far.</summary>
    private static readonly ConcurrentDictionary<(string Name, bool Mirrored), Lazy<SymbolMeshData>> Cache = new();

    /// <summary>Gives a symbol's mesh.</summary>
    /// <remarks>
    /// <para>Purpose: Builds on the first call and answers from the cache afterward.</para>
    /// <para>When to use: For each name in <see cref="Names"/>, in both directions.</para>
    /// <para>Expected outcome: The mesh data.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> for an unknown name.</para>
    /// </remarks>
    /// <param name="name">The symbol's name.</param>
    /// <param name="mirrored">Whether the symbol faces the other way.</param>
    public static SymbolMeshData Mesh(string name, bool mirrored) =>
        Cache.GetOrAdd((name, mirrored), key => new Lazy<SymbolMeshData>(() => SymbolRelief.Build(Outline(key.Name), key.Mirrored))).Value;

    /// <summary>Reads a symbol's outline from its embedded file.</summary>
    /// <remarks>
    /// <para>Purpose: The files are linked from the client's asset folder, so there is one copy of each.</para>
    /// <para>When to use: By <see cref="Mesh"/> and the tests.</para>
    /// <para>Expected outcome: The outline.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the file is not embedded.</para>
    /// </remarks>
    /// <param name="name">The symbol's name.</param>
    public static SymbolOutline Outline(string name)
    {
        using Stream stream = typeof(UnitSymbols).Assembly.GetManifestResourceStream($"units/{name}.svg")
            ?? throw new InvalidOperationException($"The symbol {name} is not embedded.");
        using var reader = new StreamReader(stream);
        return SymbolSvgReader.Read(name, reader.ReadToEnd());
    }
}
