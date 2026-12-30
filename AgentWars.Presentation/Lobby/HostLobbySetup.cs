using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;

namespace AgentWars.Presentation.Lobby;

/// <summary>Writes the game options of the multiplayer lobby as the rows of its left column.</summary>
/// <remarks>
/// <para>Purpose: The left column shows the forces (game size, starting month) and the game options (victory, fog of war, agreements) of the match in the words of the solo screen, so that every player reads the same rules before the start.</para>
/// <para>When to use: By <see cref="HostLobbyModel.Of"/>.</para>
/// <para>Expected outcome: No rows when the host sent no setup, so that an older host shows nothing wrong.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HostLobbySetup
{
    /// <summary>Lists the forces rows.</summary>
    /// <remarks>
    /// <para>Purpose: Game size and starting month.</para>
    /// <para>When to use: For the Forces part of the column.</para>
    /// <para>Expected outcome: Two rows, or none without a setup.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="setup">The setup, or null.</param>
    public static ImmutableArray<HostLobbySetupRow> Forces(LobbyOptions? setup) => setup is null
        ? []
        : [new("Size", "Game size", LobbyOptionTexts.SizeLabel(setup.Size)), new("Month", "Starting month", LobbyOptionTexts.Months[Math.Clamp(setup.StartMonth, 1, 12) - 1])];

    /// <summary>Lists the game option rows.</summary>
    /// <remarks>
    /// <para>Purpose: Victory, fog of war, step losses when they are on, agreements, and the bonuses that differ from the default.</para>
    /// <para>When to use: For the Game Options part of the column.</para>
    /// <para>Expected outcome: Victory names the turn limit when the rule has one, and agreements read "Off" when the AI commanders do not talk.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="setup">The setup, or null.</param>
    public static ImmutableArray<HostLobbySetupRow> Game(LobbyOptions? setup)
    {
        if (setup is null)
        {
            return [];
        }

        string victory = setup.Rule == AgentWars.Core.Outcomes.VictoryRule.MostCityHexesAtTurnLimit
            ? $"{LobbyOptionTexts.RuleLabel(setup.Rule)}, {LobbyOptionTexts.TurnLimitLabel(setup.TurnLimit)}"
            : LobbyOptionTexts.RuleLabel(setup.Rule);
        ImmutableArray<HostLobbySetupRow> rows =
        [
            new("Victory", "Victory", victory),
            new("Fog", "Fog of war", setup.FogOfWar ? "On" : "Off"),
            new("Agreements", "Agreements", Agreements(setup)),
        ];
        return setup.StepLosses ? rows.Insert(2, new("StepLosses", "Step losses", "On")) : rows;
    }

    /// <summary>Sums the agreement allowances in one phrase.</summary>
    /// <remarks>
    /// <para>Purpose: Five kinds fit one row when they agree, and read "Custom" when they differ.</para>
    /// <para>When to use: By <see cref="Game"/>.</para>
    /// <para>Expected outcome: "Off" without AI messages, "{allowance}, all kinds" when every kind is the same, else "Custom".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="setup">The setup.</param>
    private static string Agreements(LobbyOptions setup)
    {
        if (!setup.AiMessages)
        {
            return "Off";
        }

        ImmutableArray<AgreementAllowance> all = [.. AgreementTexts.Kinds.Select(setup.Agreements.For)];
        return all.Distinct().Count() == 1 ? AgreementTexts.AllowanceLabel(all[0]) + ", all kinds" : "Custom";
    }
}
