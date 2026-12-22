using AgentWars.Core.Battles;
using AgentWars.Core.Outcomes;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Settings;

namespace AgentWars.Presentation.Tests.Settings;

/// <summary>Tests the options for several humans in the Match tab, and who may change them.</summary>
/// <remarks>
/// <para>Purpose: The host seat changes the timer, the dropped-player rule and the pause rule while it plans. Every other seat, a locked turn and a dedicated host see them locked, and a match in this process has no such rows.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchOptionRowsTests
{
    /// <summary>The names of the rows that can change.</summary>
    private static readonly string[] Changeable = ["TurnTimer", "HumanBattles", "PlayerDrops", "PauseOnDisconnect"];

    /// <summary>Settings with each option for several humans away from its default.</summary>
    /// <remarks>
    /// <para>Purpose: A missed field shows as a default.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A 5-minute timer, ask the host, all-human pause and every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchSettings Odd() => new(GameSize.Medium, VictorySettings.ForRequest(VictoryRule.LastSideStanding, null), false)
    {
        Humans = new HumanSettings(5, PlayerDrops.AskHost, PauseOnDisconnect.AllHumanOnly, KnockedOutSee.EverySide),
    };

    /// <summary>Reads one row.</summary>
    /// <remarks>
    /// <para>Purpose: Shorter tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: An invalid operation exception when there is none or several.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="name">The row's name.</param>
    private static MatchTabRow Row(MatchTabModel model, string name) => model.Sections.SelectMany(section => section.Rows).Single(row => row.Name == name);

    /// <summary>The rows show the values in force with their words.</summary>
    /// <remarks>
    /// <para>Purpose: The same words as the lobby's rows.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The labels and values of the four rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRowsShowTheValuesInForce()
    {
        var model = MatchTabModel.Of(new MatchOptionsEdit(Odd(), 1), new MatchTabInput { CanChange = true, Network = true });

        Assert.Equal("5:00", Row(model, "TurnTimer").Value);
        Assert.Equal("Pause and ask the host", Row(model, "PlayerDrops").Value);
        Assert.Equal("All-human matches only", Row(model, "PauseOnDisconnect").Value);
        Assert.Equal("Every side", Row(model, "KnockedOutSee").Value);
    }

    /// <summary>The host seat may change four rows, and the view of a knocked-out player stays locked.</summary>
    /// <remarks>
    /// <para>Purpose: The start of the match fixes what a knocked-out player sees.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Three open rows with their choices, and one row with none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHostSeatChangesFourRows()
    {
        var model = MatchTabModel.Of(new MatchOptionsEdit(Odd(), 1), new MatchTabInput { CanChange = true, Network = true });

        foreach (string name in Changeable)
        {
            MatchTabRow row = Row(model, name);
            Assert.True(row.IsOpen, name);
            Assert.NotEmpty(row.Choices);
        }

        Assert.Equal(6, Row(model, "TurnTimer").Choices.Length);
        Assert.Equal(["Off", "Human against AI", "Every battle with a human"], Row(model, "HumanBattles").Choices.Select(choice => choice.Label));
        Assert.False(Row(model, "KnockedOutSee").IsOpen);
        Assert.Empty(Row(model, "KnockedOutSee").Choices);
    }

    /// <summary>A guest, a locked turn and a dedicated host lock every row, with the reason in the note.</summary>
    /// <remarks>
    /// <para>Purpose: Only the host seat changes options, only while it plans, and a dedicated host has no such seat.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: No open row in each case, and the matching note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryoneElseSeesThemLockedWithTheReason()
    {
        MatchOptionsEdit edit = new(Odd(), 1);
        var guest = MatchTabModel.Of(edit, new MatchTabInput { CanChange = false, Network = true });
        var locked = MatchTabModel.Of(edit, new MatchTabInput { CanChange = true, Locked = true, Network = true });
        var dedicated = MatchTabModel.Of(edit, new MatchTabInput { CanChange = true, Network = true, Dedicated = true });

        foreach (MatchTabModel model in new[] { guest, locked, dedicated })
        {
            Assert.All(Changeable, name => Assert.False(Row(model, name).IsOpen, name));
        }

        Assert.Equal(MatchTabModel.NotHostNote, guest.Note);
        Assert.Equal(MatchTabModel.ReadOnlyNote, locked.Note);
        Assert.Equal(MatchTabModel.DedicatedNote, dedicated.Note);
        Assert.False(dedicated.Editable);
    }

    /// <summary>A match in this process has no such rows.</summary>
    /// <remarks>
    /// <para>Purpose: Solo play shows the tab as before.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: No section for the players.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASoloMatchHasNoSectionForPlayers()
    {
        var model = MatchTabModel.Of(new MatchOptionsEdit(Odd(), 1), new MatchTabInput { CanChange = true });

        Assert.DoesNotContain(model.Sections, section => section.Title == "PLAYERS");
    }

    /// <summary>A pick goes into the draft, and the edit says it is a change that is not a rule.</summary>
    /// <remarks>
    /// <para>Purpose: Apply sends the talk values, which now include the three options.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The draft holds the pick, the edit is changed but not rules, and a timer of 0 means off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APickIsAChangeThatIsNotARule()
    {
        MatchOptionsEdit edit = new(Odd(), 1);

        edit.Set(MatchField.TurnTimer, 0);
        edit.Set(MatchField.PlayerDrops, (int)PlayerDrops.StandingOrders);

        Assert.Equal(0, edit.Draft.TurnTimerMinutes);
        Assert.Equal(PlayerDrops.StandingOrders, edit.Draft.PlayerDrops);
        Assert.True(edit.Changed);
        Assert.False(edit.RulesChanged);
        Assert.True(edit.TalkChanged);
        Assert.Equal("Off", Row(MatchTabModel.Of(edit, new MatchTabInput { CanChange = true, Network = true }), "TurnTimer").Value);
    }

    /// <summary>Battles offered sits after Turn timer, and the limit between players shows only under every battle.</summary>
    /// <remarks>
    /// <para>Purpose: The rows follow the lobby's order and its hiding of the limit.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: No limit row while Battles offered is not Every; the limit right after Battles offered under Every, with six entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBattleRowsFollowTheLobbysOrder()
    {
        MatchOptionsEdit edit = new(Odd(), 1);
        var input = new MatchTabInput { CanChange = true, Network = true };
        string[] Names() => [.. MatchTabModel.Of(edit, input).Sections.Single(section => section.Title == "PLAYERS").Rows.Select(row => row.Name)];

        Assert.Equal(["TurnTimer", "HumanBattles", "PlayerDrops", "PauseOnDisconnect", "KnockedOutSee"], Names());

        edit.Set(MatchField.HumanBattles, (int)HumanBattles.Every);

        Assert.Equal(["TurnTimer", "HumanBattles", "HumanBeatLimit", "PlayerDrops", "PauseOnDisconnect", "KnockedOutSee"], Names());
        MatchTabRow limit = Row(MatchTabModel.Of(edit, input), "HumanBeatLimit");
        Assert.True(limit.IsOpen);
        Assert.Equal(["20 beats", "30 beats", "40 beats", "50 beats", "100 beats", "Unlimited"], limit.Choices.Select(choice => choice.Label));
        Assert.Equal("50 beats", limit.Value);
    }
}
