using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests that a client never receives state its seat may not see.</summary>
/// <remarks>
/// <para>Purpose: Reads every message each client receives, as encoded text, and looks for another seat's units.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionHiddenStateTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Three humans ready with no moves for three turns.</summary>
    /// <remarks>
    /// <para>Purpose: Proves no message holds another seat's unit IDs outside the units the seat can see. No one moves, so only units that start in sight can appear.</para>
    /// <para>When to use: Run it after a change to views or host messages.</para>
    /// <para>Expected outcome: Each client's messages name its own units and never another seat's, except as seen units on hexes that the view marks as visible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public Task NoClientReceivesAnotherSeatsUnits() => CheckNoLeakAsync(maps.Map, null);

    /// <summary>Plays three turns with three humans and reads every message each client got.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the in-process and the socket tests, so both transports are held to the same rule.</para>
    /// <para>When to use: By the tests that name a transport.</para>
    /// <para>Expected outcome: Passes when no message gives away a unit that the seat cannot see.</para>
    /// </remarks>
    /// <param name="map">The map of the match.</param>
    /// <param name="topology">How clients reach the session, or null for in process.</param>
    internal static async Task CheckNoLeakAsync(GameMap map, ITestTopology? topology)
    {
        await using var harness = new SessionTestHarness(map, "HHH", topology: topology);
        TestClient[] clients = [.. await Task.WhenAll(Enumerable.Range(1, 3).Select(harness.ConnectSeatedClientAsync))];

        await Task.WhenAll(clients.Select(client => PlayThreeTurnsAsync(client)));

        for (int index = 0; index < clients.Length; index++)
        {
            HostMessage[] messages = [.. clients[index].Received];
            Assert.NotEmpty(messages);
            foreach (HostMessage message in messages)
            {
                MatchView? view = message switch { SeatViewUpdate update => update.View, MatchEnded ended => ended.FinalView, _ => null };
                if (view is null)
                {
                    continue;
                }

                // Units that the view lists as seen are allowed. Everything else in the encoded message must not name another seat's unit.
                Assert.All(view.OtherUnits, unit => Assert.Contains(view.HexSightings, sighting => sighting.Cell == unit.Cell && sighting.IsVisible));
                ImmutableArray<UnitBirth> births = message is SeatViewUpdate seen ? seen.Births : message is MatchEnded finished ? finished.Births : [];
                HashSet<UnitId> known = [.. view.Own.Units.Select(unit => unit.Id), .. view.OtherUnits.Select(unit => unit.Id), .. (view.Own.LastTurn?.Combat.OwnLosses ?? []).Select(loss => loss.Unit), .. (view.Own.LastTurn?.Combat.EnemyLosses ?? []).Select(loss => loss.Unit)];
                Assert.All(births, birth => Assert.Contains(birth.Unit, known));
                string text = Encoding.UTF8.GetString(MessageCodec.Encode(message));
                using JsonDocument document = JsonDocument.Parse(text);
                string withoutSeen = StripSeenUnits(document.RootElement);
                for (int other = 0; other < clients.Length; other++)
                {
                    if (other != index)
                    {
                        string prefix = $"\"h{other + 1}-";
                        Assert.DoesNotContain(prefix, withoutSeen, StringComparison.Ordinal);
                    }
                }
            }
        }
    }

    /// <summary>Removes the parts of a view that may legitimately name other seats' units.</summary>
    /// <remarks>
    /// <para>Purpose: The units in sight and the sightings of units are the one place where another seat's unit ID may appear, so the leak check looks at what is left.</para>
    /// <para>When to use: By <see cref="CheckNoLeakAsync"/>.</para>
    /// <para>Expected outcome: The message text without <c>otherUnits</c> and <c>unitSightings</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="root">The encoded message.</param>
    /// <summary>Gives a match every kind of secret, each as a unique word.</summary>
    /// <remarks>
    /// <para>Purpose: A test can then search everything a client was sent for the words that it may not read.</para>
    /// <para>When to use: As the <c>prepare</c> of a harness with three seats: two humans and an AI, or three AI seats.</para>
    /// <para>Expected outcome: Messages of every kind of audience, an agreement with a term, a reason, a decision and a third side, a stance with a reason, a limit note and a draft of each human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The opening state.</param>
    private static MatchState WithSecrets(MatchState state)
    {
        MatchDiplomacy diplomacy = state.Diplomacy;
        diplomacy = MessageRules.AddSent(diplomacy, new SeatId(3), new SeatId(1), "WORDTOONE", 1).Diplomacy;
        diplomacy = MessageRules.AddSent(diplomacy, new SeatId(3), new SeatId(2), "WORDTOTWO", 1).Diplomacy;
        diplomacy = MessageRules.AddSent(diplomacy, new SeatId(3), null, "WORDPUBLIC", 1).Diplomacy;
        diplomacy = MessageRules.AddSent(diplomacy, new SeatId(1), new SeatId(2), "WORDHUMANS", 1).Diplomacy;
        diplomacy = MessageRules.AddSent(diplomacy, new SeatId(2), new SeatId(3), "WORDTOAI", 1).Diplomacy;
        diplomacy = AgreementRecords.Insert(diplomacy, new SideAgreement(0, new SeatId(3), new SeatId(1), AgreementKind.NonAggression, 1, 5)
        {
            Terms = "WORDTERMS",
            Reason = "WORDREASON",
            Status = AgreementStatus.Active,
            Against = new SeatId(2),
            Decision = AgreementDecision.Break,
            DecisionReason = "WORDDECISION",
            DecisionTurn = 1,
        }).Diplomacy;
        diplomacy = StanceRules.Upsert(diplomacy, new SideStance(new SeatId(3), new SeatId(1), Stance.Hostile, "WORDSTANCE", 1) { Trust = 1, Threat = 4 }).Diplomacy;
        diplomacy = diplomacy with
        {
            Drafts = [new MessageDraft(new SeatId(1), new SeatId(3), "WORDDRAFTONE"), new MessageDraft(new SeatId(2), new SeatId(3), "WORDDRAFTTWO")],
        };
        return state with { Diplomacy = diplomacy };
    }

    /// <summary>Each client is sent the words that it may read, and none that it may not.</summary>
    /// <remarks>
    /// <para>Purpose: Searches everything that two players and a watcher were sent, as JSON, for the unique words of every message, term, reason, decision, stance and draft.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: In the match a player finds Public, its own lines and its own draft, and not another player's lines or draft. After the match everyone also finds the messages of an AI, which now include the delivered drafts. Nobody ever finds a term, a reason, a decision or a stance, and the watcher finds the messages of the AI and nothing of a draft.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NoClientReceivesAWordItMayNotRead()
    {
        string[] secrets = ["WORDTERMS", "WORDREASON", "WORDDECISION", "WORDSTANCE"];
        await using var players = new SessionTestHarness(maps.Map, "HHA", turnLimit: 1, prepare: WithSecrets);
        TestClient first = await players.ConnectSeatedClientAsync(1);
        TestClient second = await players.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 1);
        await first.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await first.WaitForAsync<RequestRejected>(_ => true);
        await second.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await second.WaitForAsync<RequestRejected>(_ => true);

        string midOne = Everything(first);
        string midTwo = Everything(second);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        MatchEnded one = await first.WaitForAsync<MatchEnded>(_ => true);
        await second.WaitForAsync<MatchEnded>(_ => true);

        Assert.True(HasAll(midOne, "WORDTOONE", "WORDPUBLIC", "WORDHUMANS", "WORDDRAFTONE"));
        Assert.True(HasNone(midOne, "WORDTOTWO", "WORDTOAI", "WORDDRAFTTWO"));
        Assert.True(HasAll(midTwo, "WORDTOTWO", "WORDPUBLIC", "WORDHUMANS", "WORDTOAI", "WORDDRAFTTWO"));
        Assert.True(HasNone(midTwo, "WORDTOONE", "WORDDRAFTONE"));
        Assert.True(HasNone(midOne, secrets) && HasNone(midTwo, secrets));
        Assert.True(HasNone(Everything(first), secrets) && HasNone(Everything(second), secrets));
        Assert.True(HasAll(Everything(first), "WORDTOTWO", "WORDDRAFTONE"));
        Assert.Equal(AgreementState.Active, one.FinalView.Diplomacy.Agreements.Single().State);

        await using var watched = new SessionTestHarness(maps.Map, "AAA", turnLimit: 1, waitsForObserver: true, prepare: WithSecrets);
        TestClient watcher = await watched.ConnectClientAsync();
        await watcher.SendAsync(new ObserveRequest(null));
        await watcher.WaitForAsync<ObserverViewUpdate>(_ => true);
        await watcher.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await watcher.WaitForAsync<MatchEnded>(_ => true);

        string seenByWatcher = Everything(watcher);

        Assert.True(HasAll(seenByWatcher, "WORDTOONE", "WORDTOTWO", "WORDPUBLIC", "WORDTOAI"));
        Assert.True(HasNone(seenByWatcher, secrets));
        Assert.True(HasNone(seenByWatcher, "WORDDRAFTONE", "WORDDRAFTTWO"));
    }

    /// <summary>Joins everything that a client was sent, as JSON text.</summary>
    /// <remarks>
    /// <para>Purpose: Joins everything that a client was sent, as JSON text.</para>
    /// <para>When to use: In the hidden state tests.</para>
    /// <para>Expected outcome: The result described above.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string Everything(TestClient client) =>
        string.Join('\n', client.Received.Select(message => Encoding.UTF8.GetString(MessageCodec.Encode(message))));

    /// <summary>Tells whether the text holds every word.</summary>
    /// <remarks>
    /// <para>Purpose: Tells whether the text holds every word.</para>
    /// <para>When to use: In the hidden state tests.</para>
    /// <para>Expected outcome: The result described above.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static bool HasAll(string text, params string[] words) => words.All(word => text.Contains(word, StringComparison.Ordinal));

    /// <summary>Tells whether the text holds none of the words.</summary>
    /// <remarks>
    /// <para>Purpose: Tells whether the text holds none of the words.</para>
    /// <para>When to use: In the hidden state tests.</para>
    /// <para>Expected outcome: The result described above.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static bool HasNone(string text, params string[] words) => words.All(word => !text.Contains(word, StringComparison.Ordinal));

    /// <summary>Removes the units that a view may list, so a search for another seat's unit finds only a leak.</summary>
    /// <remarks>
    /// <para>Purpose: Removes the units that a view may list, so a search for another seat's unit finds only a leak.</para>
    /// <para>When to use: In the hidden state tests.</para>
    /// <para>Expected outcome: The result described above.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string StripSeenUnits(JsonElement root)
    {
        string text = root.GetRawText();
        foreach (string name in new[] { "otherUnits", "unitSightings", "births" })
        {
            if (root.TryGetProperty(name, out JsonElement top))
            {
                text = text.Replace(top.GetRawText(), "[]", StringComparison.Ordinal);
            }

            if (root.TryGetProperty("view", out JsonElement view) && view.TryGetProperty(name, out JsonElement part))
            {
                text = text.Replace(part.GetRawText(), "[]", StringComparison.Ordinal);
            }

            if (root.TryGetProperty("finalView", out JsonElement final) && final.TryGetProperty(name, out JsonElement finalPart))
            {
                text = text.Replace(finalPart.GetRawText(), "[]", StringComparison.Ordinal);
            }
        }

        return text;
    }

    /// <summary>Plays three turns with no moves.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the units where they start, so a leak is easy to see.</para>
    /// <para>When to use: By <see cref="CheckNoLeakAsync"/>, once for each client.</para>
    /// <para>Expected outcome: The client has seen the view of turn 4.</para>
    /// </remarks>
    /// <param name="client">The client that plays.</param>
    private static async Task PlayThreeTurnsAsync(TestClient client)
    {
        for (int turn = 1; turn <= 3; turn++)
        {
            await client.WaitForViewAsync(update => update.View.TurnNumber == turn);
            await client.SendAsync(new ReadyRequest(turn, OrderSet.Empty));
        }

        await client.WaitForViewAsync(update => update.View.TurnNumber == 4);
    }
}
