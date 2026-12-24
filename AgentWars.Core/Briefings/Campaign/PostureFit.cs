using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Campaign;

/// <summary>What the seat knows about reaching one enemy's home.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>PostureFitFacts</c>.</para>
/// <para>When to use: Built by <see cref="PostureFit.Report"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="LandSteps">The land steps from the seat's marching force to the enemy's home, or null when out of reach.</param>
/// <param name="LandForce">The size of the force that counts.</param>
/// <param name="SeaReachable">True when a landing from the sea could reach the enemy's home.</param>
/// <param name="Garrison">The enemy's ground units in its home that the seat can see. The reference counts the same units, because it reads the seat's own view.</param>
/// <param name="MaritimeCapacity">The ground units that a lift could carry.</param>
public sealed record PostureFitFacts(int? LandSteps, int LandForce, bool SeaReachable, int Garrison, int MaritimeCapacity);

/// <summary>One enemy side and the postures that fit it.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>PostureFitRow</c>.</para>
/// <para>When to use: Built by <see cref="PostureFit.Report"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The enemy seat.</param>
/// <param name="Name">The enemy's home name.</param>
/// <param name="PactPartner">True when the seat has an active pact with it.</param>
/// <param name="Facts">What the seat knows.</param>
/// <param name="Fits">The postures that fit.</param>
public sealed record PostureFitRow(SeatId Seat, string Name, bool PactPartner, PostureFitFacts Facts, ImmutableArray<Posture> Fits);

/// <summary>The ships line and one fit row for each active enemy.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>PostureFitReport</c>.</para>
/// <para>When to use: Built once for each briefing.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ShipsLine">The line about the seat's ships.</param>
/// <param name="Rows">The rows.</param>
public sealed record PostureFitReport(string ShipsLine, IReadOnlyList<PostureFitRow> Rows);

/// <summary>Works out which posture suits each enemy.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>postureFit.ts</c>: the land steps, the sea reach and the garrison of each enemy home, and the posture lines that follow.</para>
/// <para>When to use: By the Posture section and the attention flags.</para>
/// <para>Expected outcome: The report, the fit lines and the attention bullet.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PostureFit
{
    /// <summary>The garrison at or below which blitz fits a home within reach by land.</summary>
    public const int LightGarrisonMax = 3;

    /// <summary>The infantry units one ship carries.</summary>
    public const int NavalInfantryCapacity = 4;

    /// <summary>Reports whether the enemy's home is within a short march.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>nearByLand</c>.</para>
    /// <para>When to use: By the fit rules.</para>
    /// <para>Expected outcome: True when the land steps are known and within the campaign's march limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">The facts.</param>
    public static bool NearByLand(PostureFitFacts facts) => facts?.LandSteps is { } steps && steps <= CampaignTargetSelection.MaxLandSteps;

    /// <summary>Chooses the postures that fit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>postureFitsFor</c>.</para>
    /// <para>When to use: By <see cref="Report"/>.</para>
    /// <para>Expected outcome: One or two postures.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">The facts.</param>
    public static ImmutableArray<Posture> FitsFor(PostureFitFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (NearByLand(facts))
        {
            return facts.Garrison <= LightGarrisonMax ? [Posture.Overland, Posture.Blitz] : [Posture.Overland];
        }

        if (facts.SeaReachable)
        {
            return LandingRequired(facts.Garrison) <= facts.MaritimeCapacity ? [Posture.Maritime] : [Posture.Strangle, Posture.Maritime];
        }

        return facts.LandSteps is not null ? [Posture.Overland] : [Posture.Strangle];
    }

    /// <summary>Writes the postures that fit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>postureFitsText</c>.</para>
    /// <para>When to use: By the fit line and the attention bullet.</para>
    /// <para>Expected outcome: The phrase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fits">The postures.</param>
    public static string FitsText(ImmutableArray<Posture> fits) => string.Join(',', fits.Select(Postures.Name)) switch
    {
        "overland,blitz" => "overland, or blitz while its home is this lightly held",
        "strangle,maritime" => "strangle, then maritime",
        _ => string.Join(", ", fits.Select(Postures.Name)),
    };

    /// <summary>Writes the fit line of one enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>postureFitLine</c>.</para>
    /// <para>When to use: By the Posture section.</para>
    /// <para>Expected outcome: The bullet line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    public static string Line(PostureFitRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        string reason = string.Empty;
        if (row.Fits.Length == 2 && row.Fits[0] == Posture.Strangle && row.Fits[1] == Posture.Maritime)
        {
            int required = LandingRequired(row.Facts.Garrison);
            reason = required == OperationRules.MinGroundUnits
                ? string.Create(CultureInfo.InvariantCulture, $", but maritime could land only {row.Facts.MaritimeCapacity}, fewer than the {required} any landing needs")
                : string.Create(CultureInfo.InvariantCulture, $", so a landing needs {required}, more than the {row.Facts.MaritimeCapacity} maritime could land");
        }

        return $"- Fit, {row.Name}{(row.PactPartner ? " (active pact)" : string.Empty)}: {ReachText(row.Facts)}. Its home holds {GroundUnits(row.Facts.Garrison)}{reason}. Fits: {FitsText(row.Fits)}.";
    }

    /// <summary>Writes the ships line and the fit lines.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>postureFitLinesFrom</c>.</para>
    /// <para>When to use: By the Posture section.</para>
    /// <para>Expected outcome: The lines, none for a missing report.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="report">The report, or null.</param>
    public static IReadOnlyList<string> Lines(PostureFitReport? report) => report is null ? [] : [report.ShipsLine, .. report.Rows.Select(Line)];

    /// <summary>Builds the report of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildPostureFitReport</c>.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The report.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    public static PostureFitReport Report(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        MatchState state = view.State;
        Owner own = Owner.Of(view.Seat);
        MatchUnit[] ownUnits = [.. state.Units.Where(unit => unit.Owner == own)];
        MatchUnit[] ground = [.. ownUnits.Where(unit => LiftRules.IsGround(unit.Type))];
        MatchUnit[] marching = [.. ground.Where(unit => unit.Carrier is null)];
        int landForce = CampaignTargetSelection.LandForce(marching.Length);
        int navalCap = UnitCaps.ForSize(state.Settings.Size).Naval;
        int maritimeCapacity = Math.Min(NavalInfantryCapacity * navalCap, (int)Math.Floor(ground.Length * PostureSettings.For(Posture.Maritime).LiftGroundShare));
        int naval = ownUnits.Count(unit => unit.Type == UnitType.Naval);
        var terrain = new LiftTerrain(view);
        bool hasPort = state.Control.Any(pair => pair.Value == own && state.Infrastructure.GetValueOrDefault(pair.Key).Seaports > 0 && terrain.EmbarkLegal(pair.Key));
        IReadOnlySet<SeatId> partners = CampaignPactPartners.PartnersOf(state, view.Seat);
        List<PostureFitRow> rows = [];
        foreach (MatchSeat enemy in state.Seats.Where(seat => seat.Id != view.Seat && seat.IsActive))
        {
            HashSet<HexCell> home = [.. enemy.Home.Hexes];
            Dictionary<HexCell, int> fromHome = CampaignLand.Steps(view.Map, enemy.Home.Hexes.Where(terrain.LandUnitCanEnter), CampaignRules.ReachLimitSteps);
            int[] distances = [.. marching.Select(unit => fromHome.TryGetValue(unit.Cell, out int steps) ? (int?)steps : null).OfType<int>()];
            var facts = new PostureFitFacts(
                CampaignTargetSelection.ForceLandSteps(distances, landForce),
                landForce,
                hasPort && enemy.Home.Hexes.Any(cell => state.Infrastructure.GetValueOrDefault(cell).UrbanCells > 0 && !terrain.LandingHexes(cell).IsEmpty),
                view.Units.Count(unit => unit.Owner == Owner.Of(enemy.Id) && LiftRules.IsGround(unit.Type) && home.Contains(unit.Cell)),
                maritimeCapacity);
            rows.Add(new PostureFitRow(enemy.Id, enemy.Home.DisplayName, partners.Contains(enemy.Id), facts, FitsFor(facts)));
        }

        return new PostureFitReport(string.Create(CultureInfo.InvariantCulture, $"- Ships: {naval} of your naval cap of {navalCap}. On maritime a campaign lift could carry up to {GroundUnits(maritimeCapacity)}."), rows);
    }

    /// <summary>Writes the attention bullet about the posture.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>postureAttentionBullet</c>: names the posture that fits the holder of the campaign target when the current one does not.</para>
    /// <para>When to use: By the attention flags.</para>
    /// <para>Expected outcome: The bullet without its dash, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="report">The report.</param>
    /// <param name="holder">The seat holding the campaign target, or null.</param>
    /// <param name="current">The posture in force.</param>
    /// <param name="declared">True when the seat declared the posture.</param>
    /// <param name="holdUntilTurn">The turn from which the posture may change, or null.</param>
    public static string? AttentionBullet(PostureFitReport? report, SeatId? holder, Posture current, bool declared, int? holdUntilTurn)
    {
        PostureFitRow? row = report?.Rows.FirstOrDefault(candidate => candidate.Seat == holder);
        if (row is null || row.Fits.Contains(current))
        {
            return null;
        }

        string lead = $"Posture: your campaign target is held by {row.Name}, and {FitsText(row.Fits)} fits it.";
        return holdUntilTurn is null
            ? $"{lead} You are on {Postures.Name(current)}{(declared ? string.Empty : " by default")}. Set \"posture\" in your reply to change it."
            : string.Create(CultureInfo.InvariantCulture, $"{lead} You are on {Postures.Name(current)} until turn {holdUntilTurn}.");
    }

    /// <summary>Gives the ground units a landing against a garrison needs.</summary>
    /// <remarks>
    /// <para>Purpose: Asks the sea campaign rules how many units a lift must carry against a garrison, with nothing already ashore and no other help.</para>
    /// <para>When to use: By the fit rules and by Line when they compare a garrison with what maritime could land.</para>
    /// <para>Expected outcome: The required unit count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="garrison">The enemy ground units in its home.</param>
    private static int LandingRequired(int garrison) => CampaignSeaRules.LiftRequiredUnits(garrison, 0, 0);

    /// <summary>Writes a ground unit count with the right noun.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the fit lines grammatical for one unit and for many.</para>
    /// <para>When to use: By Line and by the ships line of the report.</para>
    /// <para>Expected outcome: Text such as "1 ground unit" or "3 ground units".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The number of units.</param>
    private static string GroundUnits(int count) => string.Create(CultureInfo.InvariantCulture, $"{count} {Counted.Word(count, "ground unit", "ground units")}");

    /// <summary>Says how far the seat's ground force is from an enemy home.</summary>
    /// <remarks>
    /// <para>Purpose: Explains why a posture fits: the force is already in the home, near by land, too far for land but reachable by sea, or reachable only by sea or not at all.</para>
    /// <para>When to use: By Line, for the first clause of a fit bullet.</para>
    /// <para>Expected outcome: A clause such as "2 of your ground units are 3 land steps from its home".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">The reach facts of one enemy.</param>
    private static string ReachText(PostureFitFacts facts)
    {
        string force = facts.LandForce == 1 ? "1 of your ground units is" : string.Create(CultureInfo.InvariantCulture, $"{facts.LandForce} of your ground units are");
        if (facts.LandSteps == 0)
        {
            return $"{force} in its home";
        }

        if (facts.LandSteps is { } steps)
        {
            return NearByLand(facts)
                ? string.Create(CultureInfo.InvariantCulture, $"{force} {steps} {Counted.Word(steps, "land step", "land steps")} from its home")
                : string.Create(CultureInfo.InvariantCulture, $"{force} {steps} land steps from its home, too far to march, {(facts.SeaReachable ? "but it can be reached by sea" : "and it cannot be reached by sea")}");
        }

        return facts.SeaReachable ? "it can be reached only by sea" : "it cannot be reached by land or sea";
    }
}
