using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Covers the workspace of a consultation about the turn while a battle stands open.</summary>
/// <remarks>
/// <para>Purpose: In the reference the AI sides plan a turn while an offered battle is open. A party of that battle must then get the prompt and the tools of the turn, not those of the battle.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StrategicWorkspaceTests
{
    /// <summary>Gives the global match a battle between seat 1 and seat 2.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the state in which a consultation about the turn meets an open battle.</para>
    /// <para>When to use: At the start of each test.</para>
    /// <para>Expected outcome: The map, the state with the battle and the first seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState Fighting, SeatId Seat) Staged() =>
        (StoredStates.Map("global"), StoredBattleStates.HumanBattle(), new SeatId(1));

    /// <summary>A strategic workspace has no battle view while its seat fights.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the prompt of the turn does not turn into the prompt of the battle.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A battle workspace has a battle view, and a strategic one does not although the state holds the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrategicWorkspaceHasNoBattleViewWhileItsSeatFights()
    {
        (GameMap map, MatchState fighting, SeatId seat) = Staged();

        var strategic = new ConsultWorkspace(map, fighting, seat, withBattleView: false);
        var tactical = new ConsultWorkspace(map, fighting, seat);

        Assert.Null(strategic.Battle);
        Assert.NotNull(strategic.State.Battle);
        Assert.NotNull(tactical.Battle);
    }

    /// <summary>The prompt and the tools of a party's consultation about the turn do not change with the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the AI sides plan the turn from the same text while a battle is open as when none is.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The system prompt, every user prompt and the tool list are the same text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTurnPromptOfAPartyIsTheSameWithTheBattleOpen()
    {
        (GameMap map, MatchState fighting, SeatId seat) = Staged();
        var settings = new ConsultSettings();

        ConsultMessages open = ConsultPrompt.Build(new ConsultWorkspace(map, fighting, seat, withBattleView: false), settings);
        ConsultMessages none = ConsultPrompt.Build(new ConsultWorkspace(map, fighting with { Battle = null }, seat), settings);

        Assert.Equal(none.System, open.System);
        Assert.Equal(none.Users, open.Users);
        Assert.Equal(none.Tools, open.Tools);
    }
}
