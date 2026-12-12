using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>One resolved turn of a recorded match.</summary>
/// <remarks>
/// <para>Purpose: Reads the match header, the turn number and the recorded fields of one case.</para>
/// <para>When to use: Made by <see cref="RecordedMatches"/>, and used by every test that compares the port with a recording.</para>
/// <para>Expected outcome: The fields as recorded, with no change.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Case">The case that holds <c>[match, turn]</c> and the result.</param>
public sealed record RecordedTurn(GoldenCase Case)
{
    /// <summary>The recorded match header.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the map ID, the seed, the size, the fog setting and the seats.</para>
    /// <para>When to use: To build a match like the recorded one.</para>
    /// <para>Expected outcome: The first argument of the case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public JsonElement Match => Case.Args[0];

    /// <summary>The number of the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Tells which turn the fields belong to.</para>
    /// <para>When to use: In messages and in intel checks.</para>
    /// <para>Expected outcome: The second argument of the case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Turn => Case.Args[1].GetInt32();

    /// <summary>The recorded result object.</summary>
    /// <remarks>
    /// <para>Purpose: Gives access to every recorded field by name.</para>
    /// <para>When to use: By the tests, with <see cref="JsonElement.GetProperty(string)"/>.</para>
    /// <para>Expected outcome: The answer of the case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public JsonElement Result => Case.Answer;

    /// <summary>Whether fog of war was on in the recorded match.</summary>
    /// <remarks>
    /// <para>Purpose: Only matches with fog have intel and views.</para>
    /// <para>When to use: To skip checks that need intel.</para>
    /// <para>Expected outcome: The recorded setting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasFog => Match.GetProperty("fog").GetBoolean();
}
