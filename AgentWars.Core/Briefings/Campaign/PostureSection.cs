using System.Globalization;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Prompts;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Campaign;

/// <summary>Writes the Posture section.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>briefingSectionsPosture.ts</c>: the stored posture or the default, what it does, and the fit lines.</para>
/// <para>When to use: Once for each briefing of a seat with orders on.</para>
/// <para>Expected outcome: The section text with a first level heading.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PostureSection
{
    /// <summary>Builds the section.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that never declared a posture is told the default and how to name one.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The section text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stored">The stored posture, or null.</param>
    /// <param name="turnNumber">The turn.</param>
    /// <param name="campaignEnabled">True when the seat has a campaign.</param>
    /// <param name="fitLines">The fit lines.</param>
    public static string Build(StoredPosture? stored, int turnNumber, bool campaignEnabled, IReadOnlyList<string> fitLines)
    {
        ArgumentNullException.ThrowIfNull(fitLines);
        Posture posture = stored?.Posture ?? Postures.Default;
        string status = stored is null
            ? $"- Posture: {Postures.Name(Postures.Default)}, the default. You have not declared one. Name one with \"posture\" in your reply."
            : Status(stored, turnNumber);
        string fit = string.Concat(fitLines.Select(line => $"\n{line}"));
        return $"{HeadingText.TopLevel(SectionHeadings.Posture)}\n\n{status}\n- Effect: {EffectLine(posture, campaignEnabled)}{fit}";
    }

    /// <summary>Gives the turn from which the posture may change.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>postureHoldUntilTurn</c>.</para>
    /// <para>When to use: By the section and the attention flags.</para>
    /// <para>Expected outcome: The turn, or null when the posture may change now or was never set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stored">The stored posture, or null.</param>
    /// <param name="turnNumber">The turn.</param>
    public static int? HoldUntilTurn(StoredPosture? stored, int turnNumber) =>
        stored is null ? null : stored.SinceTurn + Postures.MinHoldTurns is var next && next > turnNumber ? next : null;

    /// <summary>Writes the line that says what a posture does.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>postureEffectLine</c>.</para>
    /// <para>When to use: By the section.</para>
    /// <para>Expected outcome: The sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="posture">The posture.</param>
    /// <param name="campaignEnabled">True when the seat has a campaign.</param>
    public static string EffectLine(Posture posture, bool campaignEnabled)
    {
        PostureSettings settings = PostureSettings.For(posture);
        CultureInfo c = CultureInfo.InvariantCulture;
        return posture switch
        {
            Posture.Maritime => string.Create(c, $"Sea and air options are listed first. Production Priorities asks for ships up to your full naval cap, and up to {Percent(settings.LiftGroundShare)} of your ground units may be lifted."),
            Posture.Strangle => "Production Priorities names another city for a missile even when one is already queued, and names a larger city for credits. Strike city, airport, and seaport cells before units.",
            Posture.Blitz => campaignEnabled
                ? string.Create(c, $"Air options are listed first and you may run {settings.AirOperationSlotFactor} times as many. The campaign assaults with {CampaignRules.AssaultMinUnitsFor(settings.CampaignAssaultFactor)} ground units massed instead of {CampaignRules.AssaultMinUnits}, and the engine launches against an objective with {settings.EngineLaunchMaxDefenders} defender in sight.")
                : string.Create(c, $"Air options are listed first and you may run {settings.AirOperationSlotFactor} times as many, and the engine launches against an objective with {settings.EngineLaunchMaxDefenders} defender in sight."),
            _ => campaignEnabled ? "Land options are listed first, and the engine launches only against objectives with no defender in sight." : "The engine launches only against objectives with no defender in sight.",
        };
    }

    /// <summary>Writes a share as a rounded percentage.</summary>
    /// <remarks>
    /// <para>Purpose: Rounds the way the reference does when it prints the lift share of a posture.</para>
    /// <para>When to use: By EffectLine for the maritime lift share.</para>
    /// <para>Expected outcome: Text such as "50%".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="share">The share as a fraction of one.</param>
    private static string Percent(double share) => string.Create(CultureInfo.InvariantCulture, $"{ReferenceNumbers.Round(share * 100)}%");

    /// <summary>Writes the posture bullet of the section.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the seat which posture is in force, since which turn, and whether it may change it now or from a later turn.</para>
    /// <para>When to use: By the section builder when a posture is on record.</para>
    /// <para>Expected outcome: The bullet text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stored">The posture on record.</param>
    /// <param name="turnNumber">The current turn.</param>
    private static string Status(StoredPosture stored, int turnNumber)
    {
        int? next = HoldUntilTurn(stored, turnNumber);
        string when = next is { } turn ? string.Create(CultureInfo.InvariantCulture, $"You may change it from turn {turn}.") : "You may change it now.";
        return string.Create(CultureInfo.InvariantCulture, $"- Posture: {Postures.Name(stored.Posture)}, set on turn {stored.SinceTurn}. {when}");
    }
}
