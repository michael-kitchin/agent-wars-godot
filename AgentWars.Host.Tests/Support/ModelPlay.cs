using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Tests.Support;

/// <summary>Which seats a test lets a model lead, and the calls that answer for them.</summary>
/// <remarks>
/// <para>Purpose: Lets the harness that plays a match from a state also run model-led seats, with one model identity for each seat so that a replaying call can tell the seats apart.</para>
/// <para>When to use: In a test that resumes a model-led match with logged replies.</para>
/// <para>Expected outcome: <see cref="Seats"/> builds the dictionary that the session takes, and <see cref="Options"/> the commander options that hold the calls.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Calls">The calls that answer every request of every led seat.</param>
/// <param name="LedSeats">The numbers of the seats that a model leads.</param>
/// <param name="Mode">When the led seats are consulted.</param>
/// <param name="Messages">Whether the led seats talk before their orders.</param>
/// <param name="Groups">The tool groups that the led seats may use, or null for every group. Without the orders group the mode that consults on events does not ask about campaigns and operations, which the engine starts by itself.</param>
internal sealed record ModelPlay(IModelCalls Calls, IReadOnlySet<int> LedSeats, ConsultMode Mode = ConsultMode.EveryTurn, bool Messages = false, ImmutableArray<string>? Groups = null)
{
    /// <summary>The prefix of the model identity that each seat gets.</summary>
    /// <remarks>
    /// <para>Purpose: Names the seat in the only value that a call carries besides the request.</para>
    /// <para>When to use: By <see cref="ModelOf"/> and <see cref="SeatOf"/>.</para>
    /// <para>Expected outcome: A seat number follows it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ModelPrefix = "test/seat";

    /// <summary>Gets the model identity of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each seat its own identity.</para>
    /// <para>When to use: When a model is made for a seat.</para>
    /// <para>Expected outcome: For example <c>test/seat2</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public static string ModelOf(SeatId seat) => ModelPrefix + seat.Number.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Gets the seat that a model identity names.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a replaying call find the seat of a request.</para>
    /// <para>When to use: In <see cref="ReplayedModelCalls"/>.</para>
    /// <para>Expected outcome: The seat whose identity this is.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> for an identity that did not come from <see cref="ModelOf"/>.</para>
    /// </remarks>
    /// <param name="modelId">The identity.</param>
    public static SeatId SeatOf(string modelId)
    {
        ArgumentNullException.ThrowIfNull(modelId);
        if (!modelId.StartsWith(ModelPrefix, StringComparison.Ordinal) || !int.TryParse(modelId.AsSpan(ModelPrefix.Length), System.Globalization.CultureInfo.InvariantCulture, out int number))
        {
            throw new ArgumentException("The model is not one that a test gave to a seat.", nameof(modelId));
        }

        return new SeatId(number);
    }

    /// <summary>Makes the led seats of a session.</summary>
    /// <remarks>
    /// <para>Purpose: The same wiring that the model-led harness does, for any harness.</para>
    /// <para>When to use: When a session is built.</para>
    /// <para>Expected outcome: One led seat for each seat in <see cref="LedSeats"/>, each with its own model identity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seats of the match.</param>
    public IReadOnlyDictionary<SeatId, ModelSeat> Seats(SeatList seats)
    {
        ArgumentNullException.ThrowIfNull(seats);
        var settings = new ConsultSettings { EnabledGroups = Groups, Messages = Messages };
        return seats.Seats.Where(seat => LedSeats.Contains(seat.Id.Number)).ToDictionary(
            seat => seat.Id,
            seat => new ModelSeat(new ModelCommander(Calls, new SeatModel(new ApiKey("test-key-not-real"), ModelOf(seat.Id), null, ProviderSort.Throughput), settings, null, null), Mode));
    }

    /// <summary>Makes the commander options of a session.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the session the calls that its AI work uses.</para>
    /// <para>When to use: When a session is built.</para>
    /// <para>Expected outcome: Options that hold <see cref="Calls"/> and have planning on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderOptions Options() => new() { Calls = Calls, PlanningOn = true };
}
