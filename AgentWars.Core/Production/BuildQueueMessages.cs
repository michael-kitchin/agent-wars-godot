namespace AgentWars.Core.Production;

/// <summary>The refusal texts of the queue edits.</summary>
/// <remarks>
/// <para>Purpose: Keeps the reference's texts in one place so that tests and edits agree.</para>
/// <para>When to use: By <see cref="BuildQueueEdits"/> and by tests.</para>
/// <para>Expected outcome: Constant texts, equal to the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BuildQueueMessages
{
    /// <summary>The refusal for an edit outside the planning phase.</summary>
    /// <remarks>
    /// <para>Purpose: A queue can be edited only while seats plan.</para>
    /// <para>When to use: When the phase is not planning.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotPlanning = "Build queue can only be edited during planning phase.";

    /// <summary>The refusal for a seat that does not control the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Only the controller edits a queue.</para>
    /// <para>When to use: When the controller is another owner or nobody.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotController = "Only the controlling player can edit this build queue.";

    /// <summary>The refusal for a hex that builds nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the seat why no item is offered.</para>
    /// <para>When to use: When the list of available items is empty.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoProduction = "Cannot build here: insufficient production capacity or infrastructure.";

    /// <summary>The refusal for a fortification that no cell allows.</summary>
    /// <remarks>
    /// <para>Purpose: Explains a skipped fortification entry.</para>
    /// <para>When to use: When the hex has no intact city cell.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoCityCell = "This hex has no intact city cell to fortify.";

    /// <summary>The refusal for a Credits item at a hex with no production.</summary>
    /// <remarks>
    /// <para>Purpose: Explains a skipped Credits entry.</para>
    /// <para>When to use: When the hex has no urban cells.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoCreditsProduction = "This hex has no production to turn into credits.";

    /// <summary>The refusal for a ship at a seaport without sea access.</summary>
    /// <remarks>
    /// <para>Purpose: Explains a skipped ship entry.</para>
    /// <para>When to use: When the hex has a seaport and no water or coast beside it.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoSeaAccess = "Ships cannot be built here: this seaport has no water or coast next to it.";

    /// <summary>The refusal for keep building with nothing queued.</summary>
    /// <remarks>
    /// <para>Purpose: Keep building repeats the last queued item, so it needs one.</para>
    /// <para>When to use: When the queue is empty and keep building is off.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string KeepNeedsQueue = "Keep building requires at least one queued unit.";

    /// <summary>The refusal for a hex that is not on the map.</summary>
    /// <remarks>
    /// <para>Purpose: A hex the map does not hold has no queue.</para>
    /// <para>When to use: When the hex is unknown.</para>
    /// <para>Expected outcome: A text of the port's own, because the reference fails with an exception text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OffMap = "That hex is not on the map.";

    /// <summary>Makes the refusal for an item that the hex cannot build.</summary>
    /// <remarks>
    /// <para>Purpose: Names the reason an entry was skipped.</para>
    /// <para>When to use: When an item is not among the available items.</para>
    /// <para>Expected outcome: The fortification, credits or sea access text, or a text that names the item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The item that was refused.</param>
    /// <param name="navalBlocked">Whether the hex has a seaport and no sea access.</param>
    public static string Unavailable(QueueItem item, bool navalBlocked) => item switch
    {
        QueueItem.Fortification => NoCityCell,
        QueueItem.Credits => NoCreditsProduction,
        QueueItem.Naval when navalBlocked => NoSeaAccess,
        _ => $"Unit type \"{BuildRules.ItemName(item)}\" is not available for this hex.",
    };
}
