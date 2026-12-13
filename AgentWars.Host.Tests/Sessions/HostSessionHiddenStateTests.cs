using System.Text;
using System.Text.Json;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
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
    private static string StripSeenUnits(JsonElement root)
    {
        string text = root.GetRawText();
        foreach (string name in new[] { "otherUnits", "unitSightings" })
        {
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
