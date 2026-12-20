using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Host.Tests.Support;

/// <summary>Makes replies for a led seat from the prompt it was sent, so that the seat does something in every part of its turn.</summary>
/// <remarks>
/// <para>Purpose: A match whose led seats answer with no orders proves little about a load, because every seat stays idle. These replies read the tables of the prompt, copy valid unit IDs and hex codes from them, and give moves, strikes, standing orders, build queues, hires, a callback, a memory, a tool call before the answer, one reply that cannot be read and one failed call, and in the talk step messages, stances and an agreement that the seat first proposes and later makes active.</para>
/// <para>When to use: As the reply function of the <see cref="FakeModelCalls"/> of a model-led match test.</para>
/// <para>Expected outcome: The same request always gets the same reply, because calls of different seats arrive in any order and a loaded run must be answered as the first run was. Nothing here reads a key or the clock.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static partial class ModelReplies
{
    /// <summary>What the world map orders of a reply do with the seat's units.</summary>
    /// <remarks>
    /// <para>Purpose: A test chooses between units that move at once, units that only get standing orders, and units that stay.</para>
    /// <para>When to use: As the argument of <see cref="Answer"/>.</para>
    /// <para>Expected outcome: <see cref="Moves"/> is the default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public enum WorldPlay
    {
        /// <summary>Moves and strikes from the Best Options table, and standing orders for the other units.</summary>
        Moves,

        /// <summary>A defend order at its own hex for every unit, one ground unit that moves onto the hex of another for the side that may move, and no strike, because a strike makes every other seat consult again.</summary>
        StandingOrders,

        /// <summary>No move, strike or standing order.</summary>
        Idle,
    }

    /// <summary>The reply of a seat that has nothing to give.</summary>
    /// <remarks>
    /// <para>Purpose: The answer when a prompt holds no table to copy from.</para>
    /// <para>When to use: By <see cref="Answer"/>.</para>
    /// <para>Expected outcome: A valid reply with no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Idle = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    /// <summary>Answers a request by what it asks for, and not by when it comes.</summary>
    /// <remarks>
    /// <para>Purpose: One entry for the talk step, the world map orders and the battle orders.</para>
    /// <para>When to use: Inside the function of a <see cref="FakeModelCalls"/>.</para>
    /// <para>Expected outcome: A talk reply for a talk request. For an orders request one in five fails with a provider error, one in five is unreadable and asks for a repair, every request of an odd turn or beat asks for a tool first, and the rest give orders. A repair is never unreadable again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    /// <param name="world">What the world map orders do with units. A test that needs two sides to stay on a contested hex gives them nothing, and the seat still builds, hires, writes memory and sets a callback.</param>
    /// <param name="builds">Whether the reply queues units and hires. A new unit has no order, so a test of the mode that consults on events leaves them out.</param>
    /// <param name="marcher">The code of the one side that also moves units in <see cref="WorldPlay.StandingOrders"/>, or null for every side. A seat is consulted again when another seat marched, so a test that needs one seat to be skipped lets only that seat march.</param>
    /// <param name="faults">Whether one reply in five fails and one in five cannot be read. A test of a mode that skips a seat that has orders turns it off, because a seat whose reply was lost has no orders and is consulted again.</param>
    public static ChatResult Answer(ChatRequest request, WorldPlay world = WorldPlay.Moves, bool faults = true, bool builds = true, string? marcher = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        // After a tool call the last message is the tool's answer, so the prompt is the last message of the user.
        string user = request.Messages.LastOrDefault(message => string.Equals(message["role"]?.GetValue<string>(), "user", StringComparison.Ordinal))?["content"]?.GetValue<string>() ?? string.Empty;
        if (string.Equals(request.Label, "requestTalk", StringComparison.Ordinal))
        {
            return FakeModelCalls.Text(Talk(user));
        }

        bool inBattle = user.Contains("tactical beat", StringComparison.Ordinal);
        bool afterTool = request.Messages.Any(message => string.Equals(message["role"]?.GetValue<string>(), "tool", StringComparison.Ordinal));
        // The bucket depends on the side and the turn or beat only, so it does not change when the rest of a prompt does and the same places fail in every run.
        Match number = BeatOrTurn().Match(user);
        Match side = FirstUnit().Match(user);
        int bucket = Bucket(side.Success ? side.Groups[1].Value : string.Empty, number.Success ? number.Groups[1].Value : string.Empty);
        if (!faults && bucket < 2)
        {
            bucket = 4;
        }

        bool repair = string.Equals(request.Label, "requestOrders repair", StringComparison.Ordinal);
        // The tool call is a function of the prompt too: every request of an odd turn, or of an odd beat in a battle, calls the rules tool once before it answers.
        bool tool = request.Tools is not null && !afterTool && number.Success && int.Parse(number.Groups[1].Value, CultureInfo.InvariantCulture) % 2 == 1;
        return bucket switch
        {
            _ when tool => FakeModelCalls.Tool("rules", """{"topic":"movement"}"""),
            0 when !repair => ChatResult.Failure("The provider is busy.", 503),
            1 when !repair => FakeModelCalls.Text("This is not the reply that was asked for."),
            _ => FakeModelCalls.Text(Orders(user, inBattle, world, builds, marcher == null || (FirstUnit().Match(user) is { Success: true } me && string.Equals(me.Groups[1].Value, marcher, StringComparison.Ordinal)))),
        };
    }

    /// <summary>Gives a request one of five buckets, from its side and its turn or beat.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which requests fail (bucket 0) and which cannot be read (bucket 1), the same ones in every run.</para>
    /// <para>When to use: By <see cref="Answer"/>.</para>
    /// <para>Expected outcome: A number from 0 to 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="side">The code of the side that asks.</param>
    /// <param name="when">The turn or beat as text.</param>
    private static int Bucket(string side, string when)
    {
        uint hash = 2166136261;
        foreach (char letter in side + ":" + when)
        {
            hash = (hash ^ letter) * 16777619;
        }

        return (int)(hash % 5);
    }

    /// <summary>Makes the reply to the talk step.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every other active side a message and a stance, and records an agreement with the first one: proposed when none is held, active once it is on the list.</para>
    /// <para>When to use: By <see cref="Answer"/> for a talk request, in the world step and in a battle.</para>
    /// <para>Expected outcome: A reply that the talk parser reads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="user">The prompt.</param>
    private static string Talk(string user)
    {
        List<string> others = [];
        foreach (string[] cells in Rows(user, "## Sides"))
        {
            if (cells.Length >= 3 && !cells[0].Contains("(you)", StringComparison.Ordinal) && string.Equals(cells[2], "Active", StringComparison.Ordinal))
            {
                others.Add(cells[1]);
            }
        }

        int turn = int.Parse(TurnOf().Match(user).Groups[1].Value, CultureInfo.InvariantCulture);
        string[] stances = ["wary", "neutral", "cordial", "hostile"];
        var messages = new JsonArray([.. others.Select(code => (JsonNode)new JsonObject { ["to"] = code, ["text"] = $"Turn {turn.ToString(CultureInfo.InvariantCulture)}: hold your line and I hold mine, {code}." })]);
        var stanceRows = new JsonArray([.. others.Select((code, index) => (JsonNode)new JsonObject
        {
            ["toward"] = code,
            ["stance"] = stances[(turn + index) % stances.Length],
            ["trust"] = (turn + index) % 5,
            ["threat"] = (turn + 2 * index) % 5,
            ["reason"] = "Judged by what it did this turn.",
        })]);
        var agreements = new JsonArray();
        if (others.Count > 0 && !user.Contains("(battle", StringComparison.Ordinal) && !user.Contains("battle beat", StringComparison.Ordinal))
        {
            agreements.Add(Agreement(user, others.FirstOrDefault(code => code.StartsWith('a')) ?? others[0], turn));
        }

        return new JsonObject { ["messages"] = messages, ["stances"] = stanceRows, ["agreements"] = agreements }.ToJsonString();
    }

    /// <summary>Makes the agreement row of the talk step.</summary>
    /// <remarks>
    /// <para>Purpose: Proposes a non-aggression agreement while the seat holds none with the side, sets the proposed one to active, and ends an active one, so that the draws that agreement limits make are taken.</para>
    /// <para>When to use: By <see cref="Talk"/>.</para>
    /// <para>Expected outcome: A row with id 0 when the agreements section lists none with the side, or the row of the listed one made active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="user">The prompt.</param>
    /// <param name="side">The code of the side.</param>
    /// <param name="turn">The turn.</param>
    private static JsonObject Agreement(string user, string side, int turn)
    {
        string section = Section(user, "## Your agreements", "### Agreement limits");
        Match listed = ListedAgreement().Match(section);
        int id = listed.Success && string.Equals(listed.Groups[2].Value, side, StringComparison.Ordinal) ? int.Parse(listed.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        bool kept = id != 0 && string.Equals(listed.Groups[3].Value, "active", StringComparison.Ordinal);
        return new JsonObject
        {
            ["id"] = id,
            ["with"] = side,
            ["kind"] = "non_aggression",
            ["terms"] = "Neither side strikes the other.",
            ["zone"] = new JsonArray(),
            ["against"] = "none",
            ["endTurn"] = turn + 4,
            ["status"] = id == 0 ? "proposed" : (kept ? "ended" : "active"),
            ["intent"] = "opportunistic",
            ["reason"] = "A quiet front lets me mass elsewhere.",
        };
    }

    /// <summary>Makes the reply to an orders request from the tables of the prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the seat something to do in each field that its envelope has.</para>
    /// <para>When to use: By <see cref="Answer"/>.</para>
    /// <para>Expected outcome: Moves and strikes copied from the Best Options table, standing orders for the units that have none, and on the world map a build queue, a hire, a callback and a memory write.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="user">The prompt.</param>
    /// <param name="inBattle">Whether the prompt is a battle beat's.</param>
    /// <param name="world">What a world map prompt gets.</param>
    /// <param name="builds">Whether a world map prompt gets build queues and hires.</param>
    /// <param name="marches">Whether this side moves units by hand when the plan is <see cref="WorldPlay.StandingOrders"/>.</param>
    private static string Orders(string user, bool inBattle, WorldPlay world, bool builds, bool marches)
    {
        Match turnMatch = TurnOf().Match(user);
        if (!turnMatch.Success)
        {
            return Idle;
        }

        int turn = int.Parse(turnMatch.Groups[1].Value, CultureInfo.InvariantCulture);
        HashSet<string> used = [];
        var orders = new JsonArray();
        var airStrikes = new JsonArray();

        foreach (string[] cells in inBattle || world != WorldPlay.Idle ? Rows(user, "### Best Options This Turn") : [])
        {
            if (cells.Length < 3 || cells[0].Length == 0)
            {
                continue;
            }

            if (!inBattle && world == WorldPlay.StandingOrders)
            {
                continue;
            }

            string[] ids = [.. cells[0].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Where(used.Add)];
            string target = cells[2].Split(',', StringSplitOptions.TrimEntries)[0];
            if (ids.Length == 0 || target.Length == 0)
            {
                continue;
            }

            switch (cells[1])
            {
                case "air strike":
                    if (world == WorldPlay.StandingOrders)
                    {
                        break;
                    }

                    airStrikes.Add(new JsonObject { ["unitId"] = ids[0], ["targetHexCode"] = target, ["targetType"] = "units" });
                    break;
                case "ranged":
                    orders.Add(new JsonObject { ["action"] = "ranged_attack", ["unitIds"] = new JsonArray([.. ids.Select(id => (JsonNode)JsonValue.Create(id)!)]), ["targetHexCode"] = target });
                    break;
                default:
                    orders.Add(new JsonObject { ["action"] = "explicit_move", ["unitIds"] = new JsonArray([.. ids.Select(id => (JsonNode)JsonValue.Create(id)!)]), ["destination"] = target });
                    break;
            }
        }

        if (!inBattle && world == WorldPlay.StandingOrders)
        {
            AddDefendOrders(user, orders);
            if (marches)
            {
                AddShuffle(user, orders);
            }
        }
        else if (!inBattle && world != WorldPlay.Idle)
        {
            AddStandingOrders(user, used, orders);
        }

        var reply = new JsonObject
        {
            ["strategy"] = $"Turn {turn.ToString(CultureInfo.InvariantCulture)}: press where the table offers an option.",
            ["propaganda"] = "Hold fast.",
            ["orders"] = orders,
            ["airStrikes"] = airStrikes,
            ["callbacks"] = new JsonArray(new JsonObject { ["event"] = "turns", ["params"] = new JsonObject { ["n"] = 2 } }),
        };
        if (inBattle)
        {
            reply["exitBattle"] = false;
        }
        else
        {
            reply["memoryUpdates"] = Memory(turn);
            reply["productionOrders"] = builds ? Production(user, turn) : new JsonArray();
        }

        return reply.ToJsonString();
    }

    /// <summary>Gives every unit of the status table a defend order at its own hex.</summary>
    /// <remarks>
    /// <para>Purpose: The mode that consults on events asks a seat again when one of its units has no order. A defend order holds for good, and together with a move that the seat gives by hand it is what lets that mode skip a seat.</para>
    /// <para>When to use: By <see cref="Orders"/> in <see cref="WorldPlay.StandingOrders"/>.</para>
    /// <para>Expected outcome: One assign_order row for each unit of the Unit Status and Threats table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="user">The prompt.</param>
    /// <param name="orders">The orders so far.</param>
    private static void AddDefendOrders(string user, JsonArray orders)
    {
        foreach (string[] cells in Rows(user, "## Unit Status and Threats"))
        {
            if (cells.Length >= 3 && cells[0].Length > 0)
            {
                orders.Add(new JsonObject { ["action"] = "assign_order", ["unitId"] = cells[0], ["order"] = new JsonObject { ["type"] = "defend", ["defendHex"] = cells[2] } });
            }
        }
    }

    /// <summary>Moves one ground unit onto the hex of another unit of the same seat.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that moved by hand is not idle, and a move between two hexes of its own gives no enemy a new place in range, so the mode that consults on events has no event to ask about. The unit's defend order brings it back the next turn, so it moves again.</para>
    /// <para>When to use: By <see cref="Orders"/> in <see cref="WorldPlay.StandingOrders"/>, for the side that may move.</para>
    /// <para>Expected outcome: One explicit_move row, or none when every unit stands on one hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="user">The prompt.</param>
    /// <param name="orders">The orders so far.</param>
    private static void AddShuffle(string user, JsonArray orders)
    {
        string[][] units = [.. Rows(user, "## Unit Status and Threats").Where(cells => cells.Length >= 3)];
        string[]? mover = units.FirstOrDefault(cells => cells[1] is "infantry" or "armor");
        string[]? other = mover is null ? null : units.FirstOrDefault(cells => !string.Equals(cells[2], mover[2], StringComparison.Ordinal) && cells[1] is "infantry" or "armor");
        if (mover is not null && other is not null)
        {
            orders.Add(new JsonObject { ["action"] = "explicit_move", ["unitIds"] = new JsonArray(JsonValue.Create(mover[0])), ["destination"] = other[2] });
        }
    }

    /// <summary>Gives each unit that has no standing order and no row yet one of the suggested destinations.</summary>
    /// <remarks>
    /// <para>Purpose: A seat whose units all march or defend has acted, so a mode that consults only on events can skip it on the next turn.</para>
    /// <para>When to use: By <see cref="Orders"/> on the world map.</para>
    /// <para>Expected outcome: One assign_order row for each unit of the Units Without Standing Orders table that no other row used. The reply reader drops a standing order for a unit that also has a move, so a unit gets one or the other. A suggestion of the form "defend CS" becomes a defend order, any other a march.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="user">The prompt.</param>
    /// <param name="used">The units that already have a row.</param>
    /// <param name="orders">The orders so far.</param>
    private static void AddStandingOrders(string user, HashSet<string> used, JsonArray orders)
    {
        foreach (string[] cells in Rows(user, "### Units Without Standing Orders"))
        {
            if (cells.Length < 3 || cells[0].Length == 0 || used.Contains(cells[0]))
            {
                continue;
            }

            string suggestion = cells[2];
            JsonObject order = suggestion.StartsWith("defend ", StringComparison.Ordinal)
                ? new JsonObject { ["type"] = "defend", ["defendHex"] = suggestion["defend ".Length..] }
                : new JsonObject { ["type"] = "march", ["destination"] = suggestion };
            orders.Add(new JsonObject { ["action"] = "assign_order", ["unitId"] = cells[0], ["order"] = order });
        }
    }

    /// <summary>Makes the memory rows of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Writes this turn's note and drops the one from two turns ago, so that the next prompt's memory table differs and a delete is taken too.</para>
    /// <para>When to use: By <see cref="Orders"/> on the world map.</para>
    /// <para>Expected outcome: One write, and from turn 3 on one delete.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn.</param>
    private static JsonArray Memory(int turn)
    {
        var rows = new JsonArray(new JsonObject { ["action"] = "write", ["key"] = $"note_{turn.ToString(CultureInfo.InvariantCulture)}", ["tier"] = "persistent", ["content"] = $"Turn {turn.ToString(CultureInfo.InvariantCulture)}: keep production moving." });
        if (turn >= 3)
        {
            rows.Add(new JsonObject { ["action"] = "delete", ["key"] = $"note_{(turn - 2).ToString(CultureInfo.InvariantCulture)}" });
        }

        return rows;
    }

    /// <summary>Makes the production rows of a turn: build queues, and a hire when the treasury allows.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the seat's cities work and the treasury a charge.</para>
    /// <para>When to use: By <see cref="Orders"/> on the world map.</para>
    /// <para>Expected outcome: A queue for each of the first two hexes of the Controlled Hex Queues table, with a type that the row lists as available, and one raise_mercenaries row for the first Raise Options hex that offers infantry when the treasury holds at least 100 credits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="user">The prompt.</param>
    /// <param name="turn">The turn.</param>
    private static JsonArray Production(string user, int turn)
    {
        var rows = new JsonArray();
        string[] preferred = ["infantry", "armor", "air", "naval"];
        int index = 0;
        foreach (string[] cells in Rows(user, "### Controlled Hex Queues").Take(2))
        {
            string[] types = cells.Length > 6 ? [.. cells[6].Split(',', StringSplitOptions.TrimEntries).Where(preferred.Contains)] : [];
            if (types.Length > 0)
            {
                rows.Add(new JsonObject { ["action"] = "set_build_queue", ["hex"] = cells[0], ["unitType"] = types[(turn + index) % types.Length], ["count"] = 1 + ((turn + index) % 2) });
            }

            index++;
        }

        Match treasury = Treasury().Match(user);
        if (treasury.Success && int.Parse(treasury.Groups[1].Value, CultureInfo.InvariantCulture) >= 100)
        {
            foreach (string[] cells in Rows(user, "### Raise Options"))
            {
                if (cells.Length >= 7 && cells[6].Contains("infantry (fee", StringComparison.Ordinal))
                {
                    rows.Add(new JsonObject { ["action"] = "raise_mercenaries", ["hex"] = cells[0], ["unitType"] = "infantry", ["count"] = 1 });
                    break;
                }
            }
        }

        return rows;
    }

    /// <summary>Reads the cells of the rows of the first table below a heading.</summary>
    /// <remarks>
    /// <para>Purpose: The prompts hold their facts in markdown tables.</para>
    /// <para>When to use: By the readers above.</para>
    /// <para>Expected outcome: One array of trimmed cells for each data row, with the header and separator rows left out. A missing heading gives no rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The prompt.</param>
    /// <param name="heading">The heading line, such as <c>### Best Options This Turn</c>.</param>
    private static IEnumerable<string[]> Rows(string text, string heading)
    {
        string[] lines = text.Split('\n');
        int start = Array.FindIndex(lines, line => string.Equals(line.TrimEnd(), heading, StringComparison.Ordinal));
        if (start < 0)
        {
            yield break;
        }

        int seen = 0;
        for (int index = start + 1; index < lines.Length; index++)
        {
            string line = lines[index].Trim();
            if (line.Length == 0 && seen > 0)
            {
                yield break;
            }

            if (!line.StartsWith('|'))
            {
                continue;
            }

            if (++seen <= 2)
            {
                continue;
            }

            yield return [.. line.Trim('|').Split('|').Select(cell => cell.Trim())];
        }
    }

    /// <summary>Cuts the text between two headings.</summary>
    /// <remarks>
    /// <para>Purpose: The agreements section is a list, not a table.</para>
    /// <para>When to use: By <see cref="Agreement"/>.</para>
    /// <para>Expected outcome: The text after the first heading and before the second, or an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The prompt.</param>
    /// <param name="from">The first heading.</param>
    /// <param name="to">The heading that ends the section.</param>
    private static string Section(string text, string from, string to)
    {
        int start = text.IndexOf(from, StringComparison.Ordinal);
        int end = start < 0 ? -1 : text.IndexOf(to, start, StringComparison.Ordinal);
        return start < 0 || end < 0 ? string.Empty : text[start..end];
    }

    /// <summary>Finds the turn number in a prompt.</summary>
    /// <remarks>
    /// <para>Purpose: The turn of the world prompt, of the talk step and of a battle beat's prompt all differ in wording.</para>
    /// <para>When to use: By the readers above.</para>
    /// <para>Expected outcome: Group 1 holds the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"(?:Current turn|Strategic turn|Diplomacy: turn):? (\d+)")]
    private static partial Regex TurnOf();

    /// <summary>Finds the code of the side that asks, from the first unit of the status table.</summary>
    /// <remarks>
    /// <para>Purpose: A request does not carry its seat, and the unit IDs start with the side's code.</para>
    /// <para>When to use: By <see cref="Answer"/>.</para>
    /// <para>Expected outcome: Group 1 holds the code, such as <c>a1</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"\| ([a-z]\d+)-[a-z]\d+")]
    private static partial Regex FirstUnit();

    /// <summary>Finds the beat of a battle prompt, or else the turn of a world prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which requests call a tool first.</para>
    /// <para>When to use: By <see cref="Answer"/>.</para>
    /// <para>Expected outcome: Group 1 holds the number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"(?:tactical beat|Current turn): (\d+)")]
    private static partial Regex BeatOrTurn();

    /// <summary>Finds the treasury of the Mercenaries section.</summary>
    /// <remarks>
    /// <para>Purpose: A hire is only worth giving when the seat can pay.</para>
    /// <para>When to use: By <see cref="Production"/>.</para>
    /// <para>Expected outcome: Group 1 holds the credits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"Treasury: (\d+) credits")]
    private static partial Regex Treasury();

    /// <summary>Finds the first agreement line of the agreements section.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the seat accept what it proposed.</para>
    /// <para>When to use: By <see cref="Agreement"/>.</para>
    /// <para>Expected outcome: Group 1 holds the agreement's id and group 2 the side's code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"Agreement (\d+) with [^\n]*?\((\w\d)\): non_aggression, [^\n]*?, (proposed|active)\.")]
    private static partial Regex ListedAgreement();
}
