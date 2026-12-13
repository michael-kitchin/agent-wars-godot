using System.Globalization;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>The rules text of postures.</summary>
/// <remarks>
/// <para>Purpose: Teaches the four postures and when each fits.</para>
/// <para>When to use: Read by the strategic context.</para>
/// <para>Expected outcome: A static method.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PostureRuleText
{
    /// <summary>Writes the Postures section.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches what a posture is and how long it holds.</para>
    /// <para>When to use: Called when the strategic context is written.</para>
    /// <para>Expected outcome: A sub heading and its lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="campaignEnabled">Whether the seat has a campaign</param>
    public static string Build(bool campaignEnabled)
    {
        GameLog.Trace("Writing the posture rules, campaign {0}", campaignEnabled);
        CultureInfo c = CultureInfo.InvariantCulture;
        string fit = string.Create(c, $"Which posture fits depends on how you can reach the enemy you mean to beat. Overland fits an enemy whose home half your ground units can reach by land within {CampaignTargetSelection.MaxLandSteps} land steps, or one you can reach only by a longer march. Blitz fits one of those whose home is lightly held. Maritime fits an enemy you can reach only by sea: its full naval cap and larger lift share are what a campaign lift needs. Strangle fits an enemy you cannot reach, or one whose home holds more ground units than you could land. The Posture section lists each enemy and the postures that fit it. When your posture does not fit the side that holds your campaign target, Attention Flags says so.");
        string effort = campaignEnabled ? "leans production, operations, and the campaign the same way" : "leans production and operations the same way";
        string overland = campaignEnabled
            ? "- overland: mass your ground units and march. Land options come first. Like the Soviet summer offensive of 1944: mass, then break through."
            : "- overland: mass your ground units and march. Like the Soviet summer offensive of 1944: mass, then break through.";
        string blitz = campaignEnabled
            ? "- blitz: assault with half the usual mass, run twice the air operations, and let the engine launch against a lightly held objective. Like the 1940 campaign in France: strike before the enemy has massed, and accept thin odds for speed."
            : "- blitz: run twice the air operations, and let the engine launch against a lightly held objective. Like the 1940 campaign in France: strike before the enemy has massed, and accept thin odds for speed.";
        string fitParagraph = campaignEnabled ? $"\n{fit}\n" : string.Empty;
        return $"{HeadingText.Sub(SectionHeadings.PostureRules)}\n\n"
            + string.Create(c, $"Your posture is what you put your effort into. The engine remembers it and {effort} until you change it. Name it with \"posture\" in every reply. It holds for {Postures.MinHoldTurns} turns before it can change. Until you name one you are on overland by default.\n\n")
            + $"{overland}\n"
            + "- maritime: build ships to your full cap and lift up to half your ground units. Sea and air options come first. Like the Pacific island-hopping campaign: land where the enemy is weak and bypass where it is strong.\n"
            + "- strangle: keep queuing a missile in a city that reaches an enemy city until you are at the missile cap, bank more credits, and strike city, airport, and seaport cells before units. Like the Combined Bomber Offensive and the Battle of the Atlantic: destroy what builds and moves the enemy's force.\n"
            + $"{blitz}\n{fitParagraph}\n"
            + "The historical names are illustrations of an idea. Decide from the map and the tables in front of you, not from how those campaigns went.";
    }
}
