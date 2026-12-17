using AgentWars.Core.Tests.Fog;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Views;

/// <summary>Tests the view that shows every side.</summary>
/// <remarks>
/// <para>Purpose: An observer's view must hold every unit, the controllers and fortifications, with no fog data.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AllSidesViewTests
{
    /// <summary>Every unit of every side is in the view, with its flag code.</summary>
    /// <remarks>
    /// <para>Purpose: Proves nothing is left out, even in a match with fog.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The seen units are the units of the state, and no sighting is sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheViewHoldsEveryUnitAndNoSightings()
    {
        var state = FogFixture.Start([AgentWars.Core.Seats.SeatKind.Human, AgentWars.Core.Seats.SeatKind.Ai, AgentWars.Core.Seats.SeatKind.Ai]);

        MatchView view = AllSidesView.For(FogFixture.Map, state);

        Assert.Equal(state.Units.Select(unit => unit.Id).Order(), view.OtherUnits.Select(unit => unit.Id).Order());
        Assert.All(view.OtherUnits, unit => Assert.NotNull(unit.OriginCode));
        Assert.Empty(view.HexSightings);
        Assert.Empty(view.UnitSightings);
        Assert.Empty(view.Own.Units);
        Assert.Equal(state.Control.Count, view.Controllers.Length);
        Assert.Equal(state.Seats.Length, view.Seats.Length);
    }

    /// <summary>City counts show in the every-side view of a Deathmatch only after it has ended.</summary>
    /// <remarks>
    /// <para>Purpose: An observer's standings need the counts once the match is over, as a seat's view already gives them.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null while the match runs, and one count for each seat after the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CityCountsAppearAfterTheEndOfADeathmatch()
    {
        var state = FogFixture.Start([AgentWars.Core.Seats.SeatKind.Ai, AgentWars.Core.Seats.SeatKind.Ai]);
        Assert.Null(AllSidesView.For(FogFixture.Map, state).CityCounts);

        var ended = state with { Phase = AgentWars.Core.State.MatchPhase.Ended, Result = new AgentWars.Core.Outcomes.MatchResult(AgentWars.Core.Outcomes.GameEndReason.MutualElimination, null) };

        Assert.Equal(2, AllSidesView.For(FogFixture.Map, ended).CityCounts?.Length);
    }
}
