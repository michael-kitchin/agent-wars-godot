using System.Globalization;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Operations;
using AgentWars.Core.Text;

namespace AgentWars.Core.Prompts;

/// <summary>The rules text of operations.</summary>
/// <remarks>
/// <para>Purpose: Teaches the sea and air operations and how to launch and cancel them.</para>
/// <para>When to use: Read by the strategic context.</para>
/// <para>Expected outcome: A static method.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OperationRuleText
{
    /// <summary>Writes the Operations section.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches what the engine runs and what a commander may command.</para>
    /// <para>When to use: Called when the strategic context is written.</para>
    /// <para>Expected outcome: A sub heading and its paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="commandsEnabled">Whether the seat may launch and cancel</param>
    /// <param name="campaignEnabled">Whether the seat has a campaign</param>
    /// <param name="talk">What the wording about pacts depends on, or null for the wording of a match without agreements</param>
    public static string Build(bool commandsEnabled, bool campaignEnabled, TalkGates? talk = null)
    {
        GameLog.Trace("Writing the operation rules, commands {0}, campaign {1}", commandsEnabled, campaignEnabled);
        CultureInfo c = CultureInfo.InvariantCulture;
        int timeoutShare = (int)ReferenceNumbers.Round(OperationRules.SeaRaidTimeoutMinShare * 100);
        var paragraphs = new List<string>
        {
            "The engine runs operations: several turns of orders that carry ground units to an enemy city by sea or by air.",
            string.Create(c, $"By sea, it musters units and ships at a port, loads them, sails to a landing beside the city, unloads, and marches onto it. If the force has not gathered after {OperationRules.MusterTimeoutTurns} turns, it sails only when the ships at the port can carry at least {timeoutShare}% of its ground units, and is called off otherwise, so keep its ships with it. A campaign lift needs only its own minimum."),
            string.Create(c, $"By air, it marches up to {OptionCopyText.AirliftInfantryCapacity} infantry units to an air unit's airport, loads them, ferries to an airport in range when it must, and drops them onto a city that holds no enemy unit in sight."),
            "The Active Operations section of the briefing lists each one and how far it has got.",
            "Units and ships in an operation already have their orders. Leave them alone and they carry on, including on turns you are not consulted. To take out a unit that is not aboard, or a ship, give it any standing order of your own; it keeps that order and the operation goes on without it. A unit aboard one of an operation's ships or air units takes no order of its own: the engine refuses it and says so next turn. A standing order on a loaded ship takes that ship and the units aboard it out together. The operation does not unload those units. An air unit in an operation does not strike; cancel the operation to get it back.",
            "Outside an operation, a standing order does not move a unit while it is aboard a ship. An explicit_move or a disembark unloads it where the ship is.",
        };
        if (campaignEnabled)
        {
            paragraphs.Insert(4, "Your land campaign is listed there too, as \"campaign\". It is described under Campaign. Operation Options may list land rows: other cities the campaign could turn to. Launching one gives the campaign that target.");
            paragraphs.Add(string.Create(c, $"A campaign lift is the campaign's own sea operation. It is listed with your operations and can be cancelled like one, but it uses a slot of its own and does not count against your sea operations. Give its units and ships no orders unless you mean to take them out. After you cancel one, the engine launches no new campaign lift for {CampaignSeaConstants.LiftCancelCooldownTurns} turns."));
        }

        if (commandsEnabled)
        {
            string[] commands =
            [
                string.Create(c, $"Operation Options lists up to {OperationRules.MenuSize} operations you could launch, with what each would gain, what it would tie up, and what stands in its way. A sea or air row is listed only while you have room for another operation by that method."),
                "Launch one with \"operations\": [{\"action\":\"launch\",\"option\":\"<letter>\"}]. You may also name a city that is not listed, with \"objective\" and \"method\" in place of \"option\".",
                "On the turn after a sea or air row was offered, the engine launches the first one it counts as clear: a row with no enemy unit in sight, or with very few when your posture allows it. It never launches a land row." + (talk is { PactKinds.Length: > 0, AgreementsEnabled: true } ? $" It never launches a row against a city held by a side you have an active {string.Join(" or ", talk.PactKinds.Select(AgreementNames.Of))} agreement with; launch that row yourself to attack that side." : string.Empty),
                "Call an operation off with {\"action\":\"cancel\",\"id\":\"<operation id>\"}: one that is still mustering frees its units, and one at sea turns back.",
            ];
            paragraphs.InsertRange(campaignEnabled ? 5 : 4, commands);
        }

        return $"{HeadingText.Sub(SectionHeadings.OperationRules)}\n\n{string.Join("\n\n", paragraphs)}";
    }
}
