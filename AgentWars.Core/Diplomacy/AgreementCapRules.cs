using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>The caps on agreements, which the options and the number of sides decide.</summary>
/// <remarks>
/// <para>Purpose: Ports the first part of <c>sideAgreementCapRules.ts</c>: how many partners one side may hold a kind with, which kinds are offered at all, and which kinds allow one agreement for each partner.</para>
/// <para>When to use: By the availability gate, and by the limits when agreements are recorded and enforced.</para>
/// <para>Expected outcome: Counts and lists with no state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementCapRules
{
    /// <summary>Returns the most partners one side may hold a kind with.</summary>
    /// <remarks>
    /// <para>Purpose: An exclusive kind needs two other sides to have a choice, a limited kind leaves one other side out, and a joint action needs a third side.</para>
    /// <para>When to use: When the caps are built.</para>
    /// <para>Expected outcome: Zero, one, the number of other sides less one, or the number of other sides, by the allowance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <param name="allowance">The allowance of the kind.</param>
    /// <param name="opponentCount">The number of other sides still in the match.</param>
    public static int PartnerCap(AgreementKind kind, AgreementAllowance allowance, int opponentCount)
    {
        int others = Math.Max(0, opponentCount);
        if (kind == AgreementKind.JointAction && others < 2)
        {
            return 0;
        }

        return allowance switch
        {
            AgreementAllowance.Off => 0,
            AgreementAllowance.Exclusive => others >= 2 ? 1 : 0,
            AgreementAllowance.Limited => others >= 2 ? others - 1 : 0,
            AgreementAllowance.Unlimited => others,
            _ => throw new ArgumentOutOfRangeException(nameof(allowance), allowance, "Not an allowance."),
        };
    }

    /// <summary>Builds the caps of every kind.</summary>
    /// <remarks>
    /// <para>Purpose: Applies <see cref="PartnerCap"/> to each kind of the options.</para>
    /// <para>When to use: When agreements are limited or offered.</para>
    /// <para>Expected outcome: One cap for each kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The match options.</param>
    /// <param name="opponentCount">The number of other sides still in the match.</param>
    public static AgreementCaps Caps(AgreementOptions options, int opponentCount)
    {
        ArgumentNullException.ThrowIfNull(options);
        int Cap(AgreementKind kind) => PartnerCap(kind, options.For(kind), opponentCount);
        return new AgreementCaps(Cap(AgreementKind.NonAggression), Cap(AgreementKind.CeasefireInPlace), Cap(AgreementKind.NoEntryZone), Cap(AgreementKind.JointAction), Cap(AgreementKind.InformationSharing));
    }

    /// <summary>Lists the kinds that a side may hold at all.</summary>
    /// <remarks>
    /// <para>Purpose: A kind with a cap of zero is not offered.</para>
    /// <para>When to use: When the prompts and the gates ask what is available.</para>
    /// <para>Expected outcome: The kinds with a cap above zero, in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="caps">The caps.</param>
    public static IReadOnlyList<AgreementKind> AvailableKinds(AgreementCaps caps)
    {
        ArgumentNullException.ThrowIfNull(caps);
        return [.. AgreementNames.Kinds.Where(kind => caps.For(kind) > 0)];
    }

    /// <summary>Lists the kinds that allow one agreement for each partner.</summary>
    /// <remarks>
    /// <para>Purpose: Exclusive and limited kinds hold one agreement with a partner, and a newer one replaces the older.</para>
    /// <para>When to use: When agreements are recorded and enforced.</para>
    /// <para>Expected outcome: The exclusive and limited kinds, in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The match options.</param>
    public static IReadOnlySet<AgreementKind> OnePerSideKinds(AgreementOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return AgreementNames.Kinds.Where(kind => options.For(kind) is AgreementAllowance.Exclusive or AgreementAllowance.Limited).ToHashSet();
    }

    /// <summary>Says which stored agreements the limits no longer allow.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sideAgreementCloseCauses</c>: for each kind the newest partners are kept up to the cap, every row of another partner is not allowed, and under one-per-side the older rows of a kept partner are replaced.</para>
    /// <para>When to use: When the options change or a side leaves the match.</para>
    /// <para>Expected outcome: The agreements to close, kind by kind, newest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The open agreements of one commander.</param>
    /// <param name="limits">The limits in force.</param>
    public static IReadOnlyList<AgreementClosure> CloseCauses(IEnumerable<AgreementCapRow> rows, AgreementLimitSet limits)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(limits);
        AgreementCapRow[] all = [.. rows];
        List<AgreementClosure> causes = [];
        foreach (AgreementKind kind in AgreementNames.Kinds)
        {
            AgreementCapRow[] newestFirst = [.. all.Where(row => row.Kind == kind).OrderByDescending(row => row.StartTurn).ThenByDescending(row => row.Id)];
            SeatId[] partners = [.. newestFirst.Select(row => row.Counterpart).Distinct()];
            HashSet<SeatId> kept = [.. partners.Take(Math.Max(0, limits.Caps.For(kind)))];
            HashSet<SeatId> seen = [];
            foreach (AgreementCapRow row in newestFirst)
            {
                bool olderWithSamePartner = !seen.Add(row.Counterpart);
                if (!kept.Contains(row.Counterpart))
                {
                    causes.Add(new AgreementClosure(row.Id, AgreementCloseCause.NotAllowed));
                }
                else if (olderWithSamePartner && limits.OnePerSideKinds.Contains(kind))
                {
                    causes.Add(new AgreementClosure(row.Id, AgreementCloseCause.Replaced));
                }
            }
        }

        return causes;
    }
}

