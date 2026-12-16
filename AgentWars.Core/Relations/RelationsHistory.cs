using System.Collections.Immutable;
using AgentWars.Core.State;

namespace AgentWars.Core.Relations;

/// <summary>The history of agreements, stances and postures of a match, turn by turn.</summary>
/// <remarks>
/// <para>Purpose: The match keeps only the latest state of each, but the charts draw them turn by turn, so the host keeps what each turn held. It sits beside the match's diplomacy and not in it, so nothing that reads for an AI side comes across it.</para>
/// <para>When to use: Held in <see cref="AgentWars.Core.State.MatchState.Relations"/>, changed only by <see cref="RelationsRecorder"/>, and written to the match file.</para>
/// <para>Expected outcome: Every list is sorted by its key, and a record with the same key replaces the old one, so recording the same change twice changes nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record RelationsHistory
{
    /// <summary>The history of a match that has had no turn.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a new match its start.</para>
    /// <para>When to use: As the default of the match state.</para>
    /// <para>Expected outcome: Six empty lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RelationsHistory Empty { get; } = new();

    /// <summary>Each AI side's stance toward each other side at each turn boundary.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the stance chart.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: Sorted by turn, seat and toward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<StanceEntry> Stances { get; init; } = [];

    /// <summary>The fixed facts of every agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Names the agreements the other lists belong to.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: One entry for each agreement, sorted by id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AgreementEntry> Agreements { get; init; } = [];

    /// <summary>The state of each agreement in each turn in which it changed.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the agreement strip.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: Sorted by id and turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AgreementVersion> Versions { get; init; } = [];

    /// <summary>The decisions to keep or break an agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the agreement strip.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: Sorted by id and turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AgreementVerdict> Verdicts { get; init; } = [];

    /// <summary>The attacks on a counterpart while an agreement was active.</summary>
    /// <remarks>
    /// <para>Purpose: Marks breaches on the agreement strip.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: Sorted by id and turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AgreementAttack> Attacks { get; init; } = [];

    /// <summary>The posture of each AI side at the end of each turn.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the posture strip.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: Sorted by turn and seat. Turn 0 holds the postures that the AI sides open the match with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PostureEntry> Postures { get; init; } = [];

    /// <summary>Sorts every list by its key.</summary>
    /// <remarks>
    /// <para>Purpose: Puts what a file gave back in the order the recorder keeps.</para>
    /// <para>When to use: After reading the match file.</para>
    /// <para>Expected outcome: The same history, sorted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The sorted history.</returns>
    public RelationsHistory Sorted() => this with
    {
        Stances = Stances.IsDefault ? [] : [.. Stances.OrderBy(StanceKey)],
        Agreements = Agreements.IsDefault ? [] : [.. Agreements.OrderBy(entry => entry.Id)],
        Versions = Versions.IsDefault ? [] : [.. Versions.OrderBy(VersionKey)],
        Verdicts = Verdicts.IsDefault ? [] : [.. Verdicts.OrderBy(VerdictKey)],
        Attacks = Attacks.IsDefault ? [] : [.. Attacks.OrderBy(AttackKey)],
        Postures = Postures.IsDefault ? [] : [.. Postures.OrderBy(PostureKey)],
    };

    /// <summary>Counts every record of every kind.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a feed tell an empty history from one with records.</para>
    /// <para>When to use: By the host and the tests.</para>
    /// <para>Expected outcome: The sum of the six lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Count => KeyedRecords.Length(Stances) + KeyedRecords.Length(Agreements) + KeyedRecords.Length(Versions) + KeyedRecords.Length(Verdicts) + KeyedRecords.Length(Attacks) + KeyedRecords.Length(Postures);

    /// <summary>Merges the records of another history into this one.</summary>
    /// <remarks>
    /// <para>Purpose: A record replaces an earlier one with the same key, so the order of updates does not matter. A client builds its store this way.</para>
    /// <para>When to use: When a client reads an update, and when a feed reads what changed.</para>
    /// <para>Expected outcome: A sorted history with every record of both, the part's record where the keys match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="part">The records to add.</param>
    /// <returns>The merged history.</returns>
    public RelationsHistory Merge(RelationsHistory part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return new RelationsHistory
        {
            Stances = KeyedRecords.Union(Stances, part.Stances, StanceKey),
            Agreements = KeyedRecords.Union(Agreements, part.Agreements, entry => entry.Id),
            Versions = KeyedRecords.Union(Versions, part.Versions, VersionKey),
            Verdicts = KeyedRecords.Union(Verdicts, part.Verdicts, VerdictKey),
            Attacks = KeyedRecords.Union(Attacks, part.Attacks, AttackKey),
            Postures = KeyedRecords.Union(Postures, part.Postures, PostureKey),
        };
    }

    /// <summary>Records a stance, replacing the one with the same turn, seat and toward.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one stance for each pair and turn.</para>
    /// <para>When to use: At each turn boundary.</para>
    /// <para>Expected outcome: The history with the entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry.</param>
    /// <returns>The new history.</returns>
    public RelationsHistory Put(StanceEntry entry) => this with { Stances = KeyedRecords.Replace(Stances, entry, StanceKey) };

    /// <summary>Records an agreement the first time it is seen.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one entry for each id.</para>
    /// <para>When to use: When an agreement first appears.</para>
    /// <para>Expected outcome: The history with the entry, or the same history when it has one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry.</param>
    /// <returns>The new history.</returns>
    public RelationsHistory Put(AgreementEntry entry) => Agreements.Any(known => known.Id == entry.Id) ? this : this with { Agreements = KeyedRecords.Replace(Agreements, entry, known => known.Id) };

    /// <summary>Records a version, replacing the one of the same agreement and turn.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the last state of each turn.</para>
    /// <para>When to use: When an agreement changes.</para>
    /// <para>Expected outcome: The history with the version.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="version">The version.</param>
    /// <returns>The new history.</returns>
    public RelationsHistory Put(AgreementVersion version) => this with { Versions = KeyedRecords.Replace(Versions, version, VersionKey) };

    /// <summary>Records a verdict, replacing the one of the same agreement and turn.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one decision for each agreement and turn.</para>
    /// <para>When to use: When a keeper decides.</para>
    /// <para>Expected outcome: The history with the verdict.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="verdict">The verdict.</param>
    /// <returns>The new history.</returns>
    public RelationsHistory Put(AgreementVerdict verdict) => this with { Verdicts = KeyedRecords.Replace(Verdicts, verdict, VerdictKey) };

    /// <summary>Records an attack, replacing the one of the same agreement and turn.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one total for each agreement and turn.</para>
    /// <para>When to use: After a turn resolves.</para>
    /// <para>Expected outcome: The history with the attack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="attack">The attack.</param>
    /// <returns>The new history.</returns>
    public RelationsHistory Put(AgreementAttack attack) => this with { Attacks = KeyedRecords.Replace(Attacks, attack, AttackKey) };

    /// <summary>Records a posture, replacing the one of the same seat and turn.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one posture for each seat and turn.</para>
    /// <para>When to use: After a turn resolves.</para>
    /// <para>Expected outcome: The history with the entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry.</param>
    /// <returns>The new history.</returns>
    public RelationsHistory Put(PostureEntry entry) => this with { Postures = KeyedRecords.Replace(Postures, entry, PostureKey) };

    /// <summary>The sort key of a stance.</summary>
    /// <remarks>
    /// <para>Purpose: Orders stances by turn, seat and toward.</para>
    /// <para>When to use: By the lists.</para>
    /// <para>Expected outcome: A tuple.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry.</param>
    /// <returns>The key.</returns>
    private static (int, int, int) StanceKey(StanceEntry entry) => (entry.TurnNumber, entry.Seat.Number, entry.Toward.Number);

    /// <summary>The sort key of a version.</summary>
    /// <remarks>
    /// <para>Purpose: Orders versions by agreement and turn.</para>
    /// <para>When to use: By the lists.</para>
    /// <para>Expected outcome: A tuple.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="version">The version.</param>
    /// <returns>The key.</returns>
    private static (int, int) VersionKey(AgreementVersion version) => (version.Id, version.TurnNumber);

    /// <summary>The sort key of a verdict.</summary>
    /// <remarks>
    /// <para>Purpose: Orders verdicts by agreement and turn.</para>
    /// <para>When to use: By the lists.</para>
    /// <para>Expected outcome: A tuple.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="verdict">The verdict.</param>
    /// <returns>The key.</returns>
    private static (int, int) VerdictKey(AgreementVerdict verdict) => (verdict.Id, verdict.TurnNumber);

    /// <summary>The sort key of an attack.</summary>
    /// <remarks>
    /// <para>Purpose: Orders attacks by agreement and turn.</para>
    /// <para>When to use: By the lists.</para>
    /// <para>Expected outcome: A tuple.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="attack">The attack.</param>
    /// <returns>The key.</returns>
    private static (int, int) AttackKey(AgreementAttack attack) => (attack.Id, attack.TurnNumber);

    /// <summary>The sort key of a posture.</summary>
    /// <remarks>
    /// <para>Purpose: Orders postures by turn and seat.</para>
    /// <para>When to use: By the lists.</para>
    /// <para>Expected outcome: A tuple.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry.</param>
    /// <returns>The key.</returns>
    private static (int, int) PostureKey(PostureEntry entry) => (entry.TurnNumber, entry.Seat.Number);
}
