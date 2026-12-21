using System.Text.Json;
using AgentWars.Core.Battles.Offers;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;

namespace AgentWars.Core.Tests.BattleMatch;

/// <summary>Compares the battles that a paused turn offers with the offer that the reference made.</summary>
/// <remarks>
/// <para>Purpose: A turn with battles pauses before its melee, and the reference recorded the contests it found there, the one an observed match chose, and which of them a player could fight.</para>
/// <para>When to use: By the turn test of the exported matches with battles, at the pause.</para>
/// <para>Expected outcome: No difference when the contests, their sides' summaries, the chosen hex and the eligible hexes are equal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleMatchOffers
{
    /// <summary>Lists the differences between a pause's offer and the exported one.</summary>
    /// <remarks>
    /// <para>Purpose: Finds a contest that the port does not see, or one that it sees and the reference did not, in both directions.</para>
    /// <para>When to use: After <see cref="StrategicTurn.ResolveToMelee"/> of a turn of an exported match.</para>
    /// <para>Expected outcome: One text for each difference, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The turn's label.</param>
    /// <param name="map">The map.</param>
    /// <param name="paused">The paused turn.</param>
    /// <param name="state">The state at the start of the turn, with the match's battle settings.</param>
    /// <param name="names">The export's seat names.</param>
    /// <param name="offer">The exported offer.</param>
    /// <param name="random">The turn's random sources: the reference probes each contest for a placement with draws that belong to the turn.</param>
    public static List<string> Differences(string label, GameMap map, PausedTurn paused, MatchState state, string[] names, JsonElement offer, IRandomSources random)
    {
        List<string> differences = [];
        if (offer.ValueKind != JsonValueKind.Object)
        {
            // The reference offered nothing, so the port must offer nothing either, whatever contests the turn holds.
            BattleOfferSet none = BattleOffers.For(map, paused, state.Settings.Battles, random);
            return none.Pauses ? [$"{label}: the port offers a battle and the reference offered none"] : [];
        }

        string Name(Owner owner) => owner == Owner.Neutral ? "neutral" : names[state.Seats.ToList().FindIndex(seat => seat.Id == owner.Seat)];
        string[] got = [.. paused.Candidates.Select(candidate => $"{candidate.Cell}|{string.Join(";", candidate.Parties.Select(party => $"{Name(party.Owner)}:{party.Summary}"))}")];
        string[] wanted = [.. offer.GetProperty("candidates").EnumerateArray().Select(row => $"{row.GetProperty("h3Index").GetString()}|{string.Join(";", row.GetProperty("parties").EnumerateArray().Select(party => $"{party.GetProperty("ownerId").GetString()}:{party.GetProperty("unitSummary").GetString()}"))}")];
        if (!got.SequenceEqual(wanted, StringComparer.Ordinal))
        {
            differences.Add($"{label}: contests: port [{string.Join(" / ", got)}] reference [{string.Join(" / ", wanted)}]");
        }

        BattleOfferSet offers = BattleOffers.For(map, paused, state.Settings.Battles, random);
        JsonElement chosen = offer.GetProperty("aiOnly");
        string? wantedChoice = chosen.ValueKind == JsonValueKind.String ? chosen.GetString() : null;
        string? gotChoice = offers.AiOnly?.Chosen?.ToString();
        if (wantedChoice != gotChoice)
        {
            differences.Add($"{label}: the observed battle: port {gotChoice ?? "none"}, reference {wantedChoice ?? "none"}");
        }

        if (offers.Seats.Length > 0)
        {
            string[] eligible = [.. offers.Seats.SelectMany(seat => seat.Offered).Select(cell => cell.ToString()).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
            string[] eligibleWanted = [.. offer.GetProperty("candidates").EnumerateArray().Where(row => row.GetProperty("tacticalEligible").GetBoolean()).Select(row => row.GetProperty("h3Index").GetString() ?? string.Empty).Order(StringComparer.Ordinal)];
            if (!eligible.SequenceEqual(eligibleWanted, StringComparer.Ordinal))
            {
                differences.Add($"{label}: contests a player can fight: port [{string.Join(",", eligible)}] reference [{string.Join(",", eligibleWanted)}]");
            }
        }

        return differences;
    }
}
