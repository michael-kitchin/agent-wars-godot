using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Replies;

/// <summary>Stores the sides whose automatic fire a reply asks to hold.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>applyHoldAutomaticFireAgainstChoice</c> for a strategic consultation. A code names an active side other than the seat's own, by its side code or its seat ID. A side that was already listed keeps its first turn.</para>
/// <para>When to use: Once for each final reply that has a choice.</para>
/// <para>Expected outcome: The seat's spared sides in the workspace follow the reply, or stay when nothing listed names a side. A code that names no side gets its own reason.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HoldFireApplication
{
    private const int ShownCodeLength = 12;
    private const string NoListedCode = "holdAutomaticFireAgainst dropped: no listed code names an active side other than your own.";

    /// <summary>Applies the choice.</summary>
    /// <remarks>
    /// <para>Purpose: A clear empties the list. A replace with no code that names a side leaves the list as it was, and says so.</para>
    /// <para>When to use: Once for each final reply.</para>
    /// <para>Expected outcome: The reasons, empty when every code named a side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="choice">The choice, or null for none.</param>
    public static ImmutableArray<string> Apply(ConsultWorkspace workspace, HoldChoice? choice)
    {
        if (choice is null)
        {
            return [];
        }

        MatchState state = workspace.State;
        ImmutableArray<SparedSide> previous = state.Seats.First(seat => seat.Id == workspace.Seat).Memory.SparedSides;
        previous = previous.IsDefault ? [] : previous;
        (ImmutableArray<SeatId> listed, ImmutableArray<string> reasons) = choice is HoldChoice.Replace replace ? Resolve(state, workspace.Seat, replace.SideCodes) : ([], []);
        if (choice is HoldChoice.Replace && listed.IsEmpty)
        {
            return [.. reasons, NoListedCode];
        }

        bool changed = listed.Length != previous.Length || listed.Any(id => !previous.Any(spared => spared.Side == id));
        if (changed)
        {
            ImmutableArray<SparedSide> next = [.. listed.OrderBy(id => id.Number).Select(id => new SparedSide(id, previous.FirstOrDefault(spared => spared.Side == id)?.ListedTurn ?? state.TurnNumber))];
            workspace.TryApply(current => current.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { SparedSides = next } }));
        }

        return reasons;
    }

    private static (ImmutableArray<SeatId> Listed, ImmutableArray<string> Reasons) Resolve(MatchState state, SeatId own, ImmutableArray<string> codes)
    {
        ImmutableArray<MatchSeat> listable = [.. state.Seats.Where(seat => seat.IsActive && seat.Id != own)];
        List<SeatId> listed = [];
        ImmutableArray<string>.Builder reasons = ImmutableArray.CreateBuilder<string>();
        foreach (string code in codes)
        {
            string normalized = code.Trim().ToLowerInvariant();
            MatchSeat? seat = normalized.Length == 0 ? null : listable.FirstOrDefault(candidate => string.Equals(candidate.Code.ToString(), normalized, StringComparison.Ordinal))
                ?? listable.FirstOrDefault(candidate => string.Equals(candidate.Id.ToString(), normalized, StringComparison.Ordinal));
            if (seat is null)
            {
                reasons.Add($"holdAutomaticFireAgainst: \"{(code.Length > ShownCodeLength ? code[..ShownCodeLength] : code)}\" is not an active side other than your own, and was left out.");
            }
            else if (!listed.Contains(seat.Id))
            {
                listed.Add(seat.Id);
            }
        }

        return ([.. listed], reasons.ToImmutable());
    }
}
