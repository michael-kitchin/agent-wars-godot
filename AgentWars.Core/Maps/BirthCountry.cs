namespace AgentWars.Core.Maps;

/// <summary>The country that a unit was born in.</summary>
/// <remarks>
/// <para>Purpose: Holds the country's canonical name and its code, which units remember for origin flags and bonuses.</para>
/// <para>When to use: In unit origins.</para>
/// <para>Expected outcome: An immutable value that equal countries share.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The country's name.</param>
/// <param name="Code">The two-letter country code, or null.</param>
public sealed record BirthCountry(string Name, string? Code);
