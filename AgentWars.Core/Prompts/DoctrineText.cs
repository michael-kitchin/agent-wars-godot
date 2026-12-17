using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Prompts;

/// <summary>The doctrine paragraph of the strategic context.</summary>
/// <remarks>
/// <para>Purpose: Gives a commander the temperament of its seat in words.</para>
/// <para>When to use: Read by the context coaching.</para>
/// <para>Expected outcome: Static methods.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DoctrineText
{
    /// <summary>Writes the doctrine paragraph for a doctrine.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the seat how bold to be.</para>
    /// <para>When to use: Called when the strategic context is written.</para>
    /// <para>Expected outcome: One bullet with numbered lines, with the strategic extra line added.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="doctrine">The seat's doctrine</param>
    /// <param name="campaignEnabled">Whether the seat has a campaign</param>
    public static string Strategic(Doctrine doctrine, bool campaignEnabled)
    {
        GameLog.Trace("Writing the {0} doctrine, campaign {1}", doctrine, campaignEnabled);
        string objective = campaignEnabled ? "the campaign target" : "the nearest enemy home region";
        string gather = campaignEnabled ? "to the campaign staging hex" : "toward the nearest enemy home region";
        return doctrine switch
        {
            Doctrine.Aggressive => $"- Your doctrine is aggressive:\n    (1) Advance on {objective} from the first turn, and engage every enemy force you can reach on the way.\n    (2) Accept losses when a trade gains ground, cities, or tempo. At your unit caps, a lost unit is usually rebuilt within a turn or two.\n    (3) Strike enemy cities, airports, and seaports even when you cannot hold them; production you deny is production they lose.\n    (4) Keep only enough force at home to stop a raid from taking it.",
            Doctrine.Cautious => $"- Your doctrine is cautious:\n    (1) Hold your home region and the cities next to it, and send the rest {gather}.\n    (2) Attack only from cover or with your full massed force. Pull back exposed units rather than lose them.\n    (3) Prefer a target an enemy is already fighting a third side for.\n    (4) Strike enemy cities, airports, and seaports from range before you commit ground units.",
            _ => $"- Your doctrine is balanced:\n    (1) Advance on {objective} while your home cities are safe.\n    (2) Trade a unit for a city when the odds favor you. At your unit caps, a lost unit is usually rebuilt within a turn or two, and a lost city is not.\n    (3) Strike the cities, airports, and seaports your ground units cannot reach. Production the enemy loses is force it cannot bring.",
        };
    }

    /// <summary>Writes the doctrine block of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildDoctrineBlock</c>, which a battle prints without the production denial line that the strategic block adds for balanced and cautious.</para>
    /// <para>When to use: By the battle context.</para>
    /// <para>Expected outcome: The strategic block without its last line, except for aggressive, which has none added.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="doctrine">The doctrine.</param>
    public static string Battle(Doctrine doctrine)
    {
        GameLog.Trace("Writing the {0} doctrine of a battle", doctrine);
        string block = Strategic(doctrine, false);
        return doctrine == Doctrine.Aggressive ? block : block[..block.LastIndexOf('\n')];
    }
}
