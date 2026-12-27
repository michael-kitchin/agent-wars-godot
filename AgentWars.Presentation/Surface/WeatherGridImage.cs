using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>The coarse picture of a map's weather.</summary>
/// <remarks>
/// <para>Purpose: What the models, clouds, particles and shimmer read: red for rain, green for snow, blue for heat and alpha for the depth of cloud.</para>
/// <para>When to use: Made by <see cref="WeatherGrid.Build"/> and uploaded as a texture.</para>
/// <para>Expected outcome: An immutable record that covers the whole map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Columns">The texels across.</param>
/// <param name="Rows">The texels down.</param>
/// <param name="Rgba">Four bytes for each texel, row by row.</param>
/// <param name="CloudChunks">Whether each terrain chunk holds rain or snow, by column times the split plus row.</param>
public sealed record WeatherGridImage(int Columns, int Rows, byte[] Rgba, ImmutableArray<bool> CloudChunks);
