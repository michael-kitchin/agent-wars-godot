namespace AgentWars.Core.Storage;

/// <summary>Describes one saved match file that <see cref="SavedMatchFiles"/> found.</summary>
/// <remarks>
/// <para>Purpose: Pairs a readable file's path and last write time with its header, for the Load panel and Continue.</para>
/// <para>When to use: Made by <see cref="SavedMatchFiles"/>.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Path">The full path of the file.</param>
/// <param name="SavedAt">The last write time, in UTC.</param>
/// <param name="Header">What the file says about its match.</param>
public sealed record SavedMatchFile(string Path, DateTimeOffset SavedAt, MatchFileHeader Header);
