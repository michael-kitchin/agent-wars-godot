namespace AgentWars.Presentation.Settings;

/// <summary>The credit of one dataset behind the shipped map packs.</summary>
/// <remarks>
/// <para>Purpose: The About tab lists the datasets by name with their credit lines.</para>
/// <para>When to use: Read from <see cref="AboutTexts.MapDataCredits"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Dataset">The dataset's name, as the heading of its section in the notices file.</param>
/// <param name="Credit">The credit line, taken word for word from that section.</param>
public sealed record MapDataCredit(string Dataset, string Credit);
