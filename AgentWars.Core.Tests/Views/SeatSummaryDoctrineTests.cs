using System.Text.Json;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Fog;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Views;

/// <summary>Tests the doctrine that a seat summary reveals at the end of a match.</summary>
/// <remarks>
/// <para>Purpose: A random doctrine must stay hidden while the match runs and reach every client once it has ended.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatSummaryDoctrineTests
{
    /// <summary>The doctrine that the test gives its AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: A random choice that drew Cautious.</para>
    /// <para>When to use: In the tests below.</para>
    /// <para>Expected outcome: The value the views must reveal at the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatDoctrine Drawn = new(DoctrineChoice.Random, Doctrine.Cautious);

    /// <summary>Starts a match with a human seat and two AI seats, the second with a known doctrine.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every test the same match.</para>
    /// <para>When to use: In the tests below.</para>
    /// <para>Expected outcome: A running match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Running() =>
        FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Ai]).WithSeat(new SeatId(2), seat => seat with { Doctrine = Drawn });

    /// <summary>Makes a match end.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the result that releases the doctrine.</para>
    /// <para>When to use: In the tests below.</para>
    /// <para>Expected outcome: The match with a result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    private static MatchState Ended(MatchState state) =>
        state with { Phase = MatchPhase.Ended, Result = new MatchResult(GameEndReason.MutualElimination, null) };

    /// <summary>While the match runs, no view shows a doctrine.</summary>
    /// <remarks>
    /// <para>Purpose: A hidden random choice must not leak.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every seat's value is null in a seat's view and in the every-side view, also in the JSON.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoViewRevealsADoctrineWhileTheMatchRuns()
    {
        MatchState state = Running();

        MatchView seat = MatchViewProjection.For(FogFixture.Map, state, new SeatId(1));
        MatchView every = AllSidesView.For(FogFixture.Map, state);

        Assert.All(seat.Seats, summary => Assert.Null(summary.RevealedDoctrine));
        Assert.All(every.Seats, summary => Assert.Null(summary.RevealedDoctrine));
        using JsonDocument document = JsonDocument.Parse(JsonSerializer.Serialize(seat, ViewJson.Options));
        foreach (JsonElement summary in document.RootElement.GetProperty("Seats").EnumerateArray())
        {
            Assert.Equal(JsonValueKind.Null, summary.GetProperty("RevealedDoctrine").ValueKind);
        }
    }

    /// <summary>After the end, AI seats show their doctrine and human seats show none.</summary>
    /// <remarks>
    /// <para>Purpose: The result screen names what Random drew.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The AI seat's value in both kinds of view, and null for the human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFinishedMatchRevealsTheDoctrineOfAiSeats()
    {
        MatchState state = Ended(Running());

        foreach (MatchView view in new[] { MatchViewProjection.For(FogFixture.Map, state, new SeatId(1)), AllSidesView.For(FogFixture.Map, state) })
        {
            Assert.Equal(Drawn, view.Seats.Single(summary => summary.Id == new SeatId(2)).RevealedDoctrine);
            Assert.Null(view.Seats.Single(summary => summary.Id == new SeatId(1)).RevealedDoctrine);
        }
    }

    /// <summary>The revealed doctrine survives the view's JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Recordings and clients read the view through its JSON.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The decoded seat holds the original doctrine.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRevealedDoctrineRoundTripsThroughViewJson()
    {
        MatchView view = MatchViewProjection.For(FogFixture.Map, Ended(Running()), new SeatId(1));

        MatchView back = JsonSerializer.Deserialize<MatchView>(JsonSerializer.Serialize(view, ViewJson.Options), ViewJson.Options)!;

        Assert.Equal(Drawn, back.Seats.Single(summary => summary.Id == new SeatId(2)).RevealedDoctrine);
    }
}
