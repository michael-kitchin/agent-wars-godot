namespace AgentWars.Core.Operations;

/// <summary>The IDs that operations use.</summary>
/// <remarks>
/// <para>Purpose: The campaign has an ID of its own in the briefing, and an operation ID is built from the seat and the launch turn.</para>
/// <para>When to use: When an operation is launched or a cancel names an ID.</para>
/// <para>Expected outcome: The campaign ID and the next free operation ID.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OperationIds
{
    /// <summary>The ID that the briefing uses for the land campaign.</summary>
    /// <remarks>
    /// <para>Purpose: The commander sees the campaign in Active Operations and cannot cancel that ID.</para>
    /// <para>When to use: The campaign bullet and a cancel that names it.</para>
    /// <para>Expected outcome: The text <c>campaign</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Campaign = "campaign";

    /// <summary>Picks the ID of a new operation.</summary>
    /// <remarks>
    /// <para>Purpose: Two operations of one seat on one turn need different IDs, so the later ones take the suffixes b to z.</para>
    /// <para>When to use: When an operation is launched.</para>
    /// <para>Expected outcome: <c>&lt;seat&gt;-op&lt;turn&gt;</c>, or that with the first free suffix. When every suffix is taken the last one is returned, as the reference does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat's text.</param>
    /// <param name="existing">The seat's stored operations.</param>
    /// <param name="turn">The launch turn.</param>
    public static string Next(string seat, IEnumerable<Operation> existing, int turn)
    {
        HashSet<string> taken = [.. existing.Select(operation => operation.Id)];
        string baseId = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{seat}-op{turn}");
        if (!taken.Contains(baseId))
        {
            return baseId;
        }

        string id = baseId;
        for (char suffix = 'b'; suffix <= 'z'; suffix++)
        {
            id = baseId + suffix;
            if (!taken.Contains(id))
            {
                break;
            }
        }

        return id;
    }
}
