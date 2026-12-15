namespace AgentWars.Presentation.Lines;

/// <summary>The JSON of the border pack, as the zip stores it.</summary>
/// <remarks>
/// <para>Purpose: Mirrors <c>basemap/vectors/admin_borders.json</c> so that <c>PackReader</c> can deserialize it. <see cref="VectorPackReader"/> checks it and decodes the parts.</para>
/// <para>When to use: Only through <see cref="VectorPackReader"/>.</para>
/// <para>Expected outcome: The fields as stored, with no checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SchemaVersion">The schema, <c>1.0.0</c> for a pack the client reads.</param>
/// <param name="Kind">What the document holds, <c>admin_borders</c> here.</param>
/// <param name="QuantumDeg">The size of one stored step in degrees.</param>
/// <param name="Groups">The border groups.</param>
public sealed record BorderPackJson(string SchemaVersion, string Kind, double QuantumDeg, List<BorderGroupJson> Groups);
