using System.Collections.Immutable;
using AgentWars.Core.Battles.Offers;
using AgentWars.Core.Combat;
using AgentWars.Core.Orders;
using AgentWars.Core.State;

namespace AgentWars.Core.Turns;

/// <summary>A turn that stopped after the moves and before melee.</summary>
/// <remarks>
/// <para>Purpose: What the reference keeps in memory while a human decides whether to fight a battle: the combat so far, the merged orders, the seed of the combat stream, the number of draws made from it, and the hexes where melee would take place.</para>
/// <para>When to use: Made by <see cref="StrategicTurn.ResolveToMelee"/>, offered by <see cref="BattleOffers.For"/> and ended by <see cref="StrategicTurn.Finish"/>. It stays out of <see cref="MatchState"/>, as the reference keeps it in memory.</para>
/// <para>Expected outcome: Finishing it once gives the same result as the turn without a pause, when no hex is left to a battle. It holds no open random generator: the stream is opened again with the same seed and the draws skipped.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PausedTurn
{
    internal PausedTurn(MatchState resolving, CombatLedger ledger, IReadOnlyList<(Owner Owner, OrderSet Orders)> merged, TurnExtras extras)
    {
        Resolving = resolving;
        Ledger = ledger;
        Merged = merged;
        Extras = extras;
        TurnNumber = resolving.TurnNumber;
        CombatSeed = TurnCombat.CombatSeed(resolving);
        DrawsBeforeMelee = ledger.Dice.Drawn;
        Candidates = MeleeCandidates.Of(ledger);
    }

    /// <summary>The number of the turn being resolved.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's decision token becomes the turn number of the request.</para>
    /// <para>When to use: To check that an answer belongs to this pause.</para>
    /// <para>Expected outcome: The turn number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int TurnNumber { get; }

    /// <summary>The seed of the turn's combat stream.</summary>
    /// <remarks>
    /// <para>Purpose: The stream is opened again with this seed after the pause.</para>
    /// <para>When to use: By tests and logs.</para>
    /// <para>Expected outcome: The reference's seed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public uint CombatSeed { get; }

    /// <summary>The number of combat draws made before melee.</summary>
    /// <remarks>
    /// <para>Purpose: The stream is opened again with this many draws skipped.</para>
    /// <para>When to use: By tests and logs.</para>
    /// <para>Expected outcome: A count of zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int DrawsBeforeMelee { get; }

    /// <summary>The hexes where melee would take place, in cell order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's melee candidates, before any fog.</para>
    /// <para>When to use: By <see cref="BattleOffers.For"/>.</para>
    /// <para>Expected outcome: Hexes with two or more owners that may fight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MeleeCandidate> Candidates { get; }

    /// <summary>The state after the moves and the ranged fire, while the turn is still resolving.</summary>
    /// <remarks>
    /// <para>Purpose: What a probe of a battle's placement and a seat's sight read.</para>
    /// <para>When to use: By <see cref="BattleOffers.For"/> and the views of the offered seats.</para>
    /// <para>Expected outcome: The ledger's present state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState StateAtMelee => Ledger.State;

    internal MatchState Resolving { get; }

    internal CombatLedger Ledger { get; }

    internal IReadOnlyList<(Owner Owner, OrderSet Orders)> Merged { get; }

    internal TurnExtras Extras { get; }

    internal bool Finished { get; set; }
}
