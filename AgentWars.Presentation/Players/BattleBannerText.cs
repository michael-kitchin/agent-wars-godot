using System.Globalization;
using AgentWars.Core.Text;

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
            _ => $"{ProseList.WithAnd(battle.Sides)} are fighting a battle{where}.",
        };
        string text = string.Create(CultureInfo.InvariantCulture, $"Turn {battle.Turn} finishes resolving when the battle ends.");
        return new BattleBanner(title, text, battle.CanWatch);
    }
}
