using System.Collections.Immutable;
using AgentWars.Core.Combat;

namespace AgentWars.Core.Turns;

/// <summary>What one seat may watch of a resolved turn.</summary>
/// <remarks>
/// <para>Purpose: Lets the client replay the turn stage by stage without learning anything its seat could not see.</para>
/// <para>When to use: Sent to each seat after its turn resolves. The full form, which hides nothing, is for observers of every side.</para>
/// <para>Expected outcome: An immutable value. Each list is empty when there is nothing to show.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn that was resolved. The next planning view has the number after it.</param>
public sealed record TurnPlayback(int TurnNumber)
{
    /// <summary>The missile launches.</summary>
    /// <remarks>
    /// <para>Purpose: The first stage.</para>
    /// <para>When to use: By the client's timeline.</para>
    /// <para>Expected outcome: Rows in engine order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PlaybackLaunch> Launches { get; init; } = [];

    /// <summary>The air strikes and air drops.</summary>
    /// <remarks>
    /// <para>Purpose: The air stage's flights.</para>
    /// <para>When to use: By the client's timeline.</para>
    /// <para>Expected outcome: Rows in engine order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PlaybackFlight> Flights { get; init; } = [];

    /// <summary>The ranged fire, return fire included.</summary>
    /// <remarks>
    /// <para>Purpose: The ranged stage's lines.</para>
    /// <para>When to use: By the client's timeline.</para>
    /// <para>Expected outcome: Rows in engine order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PlaybackShot> Shots { get; init; } = [];

    /// <summary>The marches and ferries.</summary>
    /// <remarks>
    /// <para>Purpose: The movement stage.</para>
    /// <para>When to use: By the client's timeline.</para>
    /// <para>Expected outcome: Rows in unit order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PlaybackMove> Moves { get; init; } = [];

    /// <summary>The units lost, each with its stage.</summary>
    /// <remarks>
    /// <para>Purpose: Shows when each unit leaves the map.</para>
    /// <para>When to use: By the client's timeline.</para>
    /// <para>Expected outcome: Rows in loss order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PlaybackLoss> Losses { get; init; } = [];

    /// <summary>The dice of the air stage.</summary>
    /// <remarks>
    /// <para>Purpose: Dice chips under the struck hexes.</para>
    /// <para>When to use: By the client's dice chips.</para>
    /// <para>Expected outcome: The dice this seat may see, in roll order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<DieRoll> AirDice { get; init; } = [];

    /// <summary>The dice of ranged and return fire.</summary>
    /// <remarks>
    /// <para>Purpose: Dice chips under the firing stacks.</para>
    /// <para>When to use: By the client's dice chips.</para>
    /// <para>Expected outcome: The dice this seat may see, in roll order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<DieRoll> RangedDice { get; init; } = [];

    /// <summary>The dice of melee and sieges.</summary>
    /// <remarks>
    /// <para>Purpose: Dice chips under the contested hexes.</para>
    /// <para>When to use: By the client's dice chips.</para>
    /// <para>Expected outcome: The dice this seat may see, in roll order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<DieRoll> MeleeDice { get; init; } = [];
}
