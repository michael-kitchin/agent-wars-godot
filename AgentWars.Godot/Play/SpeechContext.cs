using AgentWars.Core.Seats;

namespace AgentWars.Godot.Play;

/// <summary>What the Reports tab needs to write a commander's words.</summary>
/// <remarks>
/// <para>Purpose: Names and codes come from the view, and the model from the commander's card.</para>
/// <para>When to use: By <see cref="MatchMessages"/> and <see cref="MatchReports.NoteSpeech"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="NameOf">The name of a side.</param>
/// <param name="Codes">The table that turns side codes into names.</param>
/// <param name="Viewer">The side that looks at the log, or null.</param>
/// <param name="ModelOf">The commander's model name, or null.</param>
internal sealed record SpeechContext(Func<SeatId, string> NameOf, IReadOnlyDictionary<string, string> Codes, SeatId? Viewer, Func<SeatId, string?> ModelOf);
