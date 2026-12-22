using System.Globalization;

namespace AgentWars.Presentation.Players;

/// <summary>Words the banner about another player's battle.</summary>
/// <remarks>
/// <para>Purpose: Names the sides and the continent and never the hex, because a hex would tell a seat that does not see it where the battle is. Watch is shown only to a seat that sees the battle.</para>
/// <para>When to use: When another player's battle holds the turn.</para>
/// <para>Expected outcome: A <see cref="BattleBanner"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleBannerText
{
    /// <summary>The label of the button.</summary>
    public const string WatchLabel = "Watch";

    /// <summary>Words the banner.</summary>
    /// <remarks>
    /// <para>Purpose: One sentence for one, two or more sides.</para>
    /// <para>When to use: By <see cref="MatchBanners"/> and by tests.</para>
    /// <para>Expected outcome: For example "Corsair is fighting a battle in Europe."</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    public static BattleBanner Of(BannerBattleInput battle)
    {
        ArgumentNullException.ThrowIfNull(battle);
        string where = string.IsNullOrWhiteSpace(battle.Continent) ? string.Empty : " in " + battle.Continent;
        string title = battle.Sides.Length switch
        {
            0 => "A battle is being fought" + where + ".",
            1 => $"{battle.Sides[0]} is fighting a battle{where}.",
            _ => $"{List(battle.Sides)} are fighting a battle{where}.",
        };
        string text = string.Create(CultureInfo.InvariantCulture, $"Turn {battle.Turn} finishes resolving when the battle ends.");
        return new BattleBanner(title, text, battle.CanWatch);
    }

    /// <summary>Joins names as "A", "A and B" or "A, B and C".</summary>
    /// <remarks>
    /// <para>Purpose: One list style for every banner.</para>
    /// <para>When to use: Wherever a banner names several players or sides.</para>
    /// <para>Expected outcome: The names in order, with "and" before the last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="names">The names.</param>
    public static string List(IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        return names.Count switch
        {
            0 => string.Empty,
            1 => names[0],
            _ => string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1],
        };
    }
}
