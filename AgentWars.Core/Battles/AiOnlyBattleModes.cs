using AgentWars.Core.Logging;

namespace AgentWars.Core.Battles;

/// <summary>Reads and words the AI-only battle option.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>src/shared/aiOnlyBattles.ts</c>: the request default, the stored default, the stored text and the label. The choice of the hex is ported with the battle offers.</para>
/// <para>When to use: When a match opens, when the option changes and when a match file is read or written.</para>
/// <para>Expected outcome: A request that names no mode gives Balanced, as the reference's does, and a stored value that is missing or unknown gives None. The port's new game starts with Balanced too, and a match started with a launch option keeps None unless the option names a mode. Those defaults are set where the match settings are made, not here.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AiOnlyBattleModes
{
    /// <summary>Reads the mode of a request.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>aiOnlyBattlesForRequest</c>.</para>
    /// <para>When to use: When a client or a command line names a mode.</para>
    /// <para>Expected outcome: The named mode, or Balanced for a missing or unknown name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The mode's name, or null.</param>
    public static AiOnlyBattles ForRequest(string? text)
    {
        GameLog.Trace("Reading an AI-only battle request");
        return Find(text) ?? AiOnlyBattles.Balanced;
    }

    /// <summary>Reads the mode of a stored value.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>aiOnlyBattlesFromStored</c>.</para>
    /// <para>When to use: When a match file or a stored row is read.</para>
    /// <para>Expected outcome: The stored mode, or None for a missing or unknown value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The stored text, or null.</param>
    public static AiOnlyBattles FromStored(string? text)
    {
        GameLog.Trace("Reading a stored AI-only battle mode");
        return Find(text) ?? AiOnlyBattles.None;
    }

    /// <summary>Gives the stored text of a mode.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's names: <c>balanced</c>, <c>unbalanced</c>, <c>random</c> and <c>none</c>.</para>
    /// <para>When to use: When a mode is written or logged.</para>
    /// <para>Expected outcome: Lower-case text.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a mode.</para>
    /// </remarks>
    /// <param name="mode">The mode.</param>
    public static string ToStored(AiOnlyBattles mode) => mode switch
    {
        AiOnlyBattles.None => "none",
        AiOnlyBattles.Balanced => "balanced",
        AiOnlyBattles.Unbalanced => "unbalanced",
        AiOnlyBattles.Random => "random",
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Not an AI-only battle mode."),
    };

    /// <summary>Gives the label that the reference's screen shows for a mode.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>AI_ONLY_BATTLE_LABELS</c>.</para>
    /// <para>When to use: When a client lists the modes.</para>
    /// <para>Expected outcome: <c>Default</c> for Balanced, then <c>Unbalanced</c>, <c>Random</c> and <c>None</c>.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a mode.</para>
    /// </remarks>
    /// <param name="mode">The mode.</param>
    public static string Label(AiOnlyBattles mode) => mode switch
    {
        AiOnlyBattles.Balanced => "Default",
        AiOnlyBattles.Unbalanced => "Unbalanced",
        AiOnlyBattles.Random => "Random",
        AiOnlyBattles.None => "None",
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Not an AI-only battle mode."),
    };

    /// <summary>Finds the mode with a name.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the two readers above.</para>
    /// <para>When to use: By <see cref="ForRequest"/> and <see cref="FromStored"/>.</para>
    /// <para>Expected outcome: The mode, or null for text that is not exactly a mode's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static AiOnlyBattles? Find(string? text) =>
        Enum.GetValues<AiOnlyBattles>().Where(mode => string.Equals(ToStored(mode), text, StringComparison.Ordinal)).Select(mode => (AiOnlyBattles?)mode).FirstOrDefault();
}
