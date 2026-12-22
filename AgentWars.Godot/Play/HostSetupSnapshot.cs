using System.Collections.Immutable;

using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Sessions.StandIns;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Godot.Play;

/// <summary>What the host player chose for the AI commanders and the stand-in, copied for the host's threads.</summary>
/// <remarks>
/// <para>Purpose: The commander pop-over lives on the main thread and the host builds the match on its own, so the choices (and the keys, which never leave this computer) are copied into an immutable value that the host reads when the match starts.</para>
/// <para>When to use: One for each hosted lobby. The screen's driver calls <see cref="Update"/> after each change, and the host's plan calls the readers.</para>
/// <para>Expected outcome: The readers see the last copy whole, never a half-made one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HostSetupSnapshot
{
    /// <summary>The choices copied by the last update.</summary>
    private volatile Copy _copy = new([], [], null, []);

    /// <summary>The copy of the choices.</summary>
    /// <param name="Setups">One set-up for each seat, null for a seat with none.</param>
    /// <param name="Doctrines">The doctrine of each seat.</param>
    /// <param name="StandIn">The stand-in, or null.</param>
    /// <param name="Seeds">What the commander pop-over of the match starts from, one for each AI seat.</param>
    private sealed record Copy(ImmutableArray<CommanderSetup?> Setups, ImmutableArray<DoctrineChoice> Doctrines, StandInSetup? StandIn, ImmutableArray<CommanderSeed> Seeds);

    /// <summary>Copies the choices from the model.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the host's copy equal to what the pop-over shows.</para>
    /// <para>When to use: After each change of a commander or of the seats, on the main thread.</para>
    /// <para>Expected outcome: A seat has a set-up only when it is an AI seat. The stand-in needs a model and a key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The shadow model, whose last row is the stand-in.</param>
    /// <param name="keyOf">Gives the key that the host player gave for a row, or null.</param>
    public void Update(LobbyModel model, Func<int, ApiKey?> keyOf)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(keyOf);
        int standIn = NetworkShadow.StandInRow(model);
        ImmutableArray<CommanderSetup?> setups = [.. Enumerable.Range(0, model.Rows.Length).Select(row => model.Rows[row].Kind == SeatKind.Ai
            ? new CommanderSetup(keyOf(row), model.CommanderAt(row).ModelId, model.CommanderAt(row).Effort, model.CommanderAt(row).Sort)
            : null)];
        ImmutableArray<DoctrineChoice> doctrines = [.. Enumerable.Range(0, model.Rows.Length).Select(row => model.CommanderAt(row).Doctrine)];
        CommanderChoice choice = model.CommanderAt(standIn);
        StandInSetup? stand = keyOf(standIn) is { } key && choice.HasModel
            ? new StandInSetup(key, choice.ModelId!, choice.Effort, choice.Sort, choice.Doctrine)
            : null;
        ImmutableArray<CommanderSeed> seeds = [.. Enumerable.Range(0, standIn)
            .Where(row => model.Rows[row].Kind == SeatKind.Ai)
            .Select(row => new CommanderSeed(new SeatId(row + 1), model.CommanderAt(row) with { HasKey = keyOf(row) is not null }, keyOf(row)))];
        _copy = new Copy(setups, doctrines, stand, seeds);
    }

    /// <summary>Gives the set-up of the AI seat with this lobby seat number.</summary>
    /// <remarks>
    /// <para>Purpose: The host asks for each AI seat when it builds the match.</para>
    /// <para>When to use: As the plan's commander reader.</para>
    /// <para>Expected outcome: Null for a seat with no set-up, which keeps a scripted commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat's number in the lobby, from 1.</param>
    public CommanderSetup? CommanderFor(int seat)
    {
        Copy copy = _copy;
        return seat >= 1 && seat <= copy.Setups.Length ? copy.Setups[seat - 1] : null;
    }

    /// <summary>Gives the doctrine of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: An AI seat plays by the doctrine that the host player chose.</para>
    /// <para>When to use: As the plan's doctrine reader.</para>
    /// <para>Expected outcome: Null when nothing was chosen for the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat's number in the lobby, from 1.</param>
    public DoctrineChoice? DoctrineFor(int seat)
    {
        Copy copy = _copy;
        return seat >= 1 && seat <= copy.Doctrines.Length ? copy.Doctrines[seat - 1] : null;
    }

    /// <summary>Gives what the commander pop-over of the match starts from.</summary>
    /// <remarks>
    /// <para>Purpose: The Command tab of the host player edits a seat from what the lobby chose. A seat without a seed would be edited from an empty choice, and a change would take its model and key away.</para>
    /// <para>When to use: When the hosted match is handed to the client.</para>
    /// <para>Expected outcome: One seed for each AI seat, numbered as in the match. The keys stay in this process.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<CommanderSeed> Seeds() => _copy.Seeds;

    /// <summary>Gives the stand-in commander.</summary>
    /// <remarks>
    /// <para>Purpose: The host reads it when the match is built.</para>
    /// <para>When to use: As the plan's stand-in reader.</para>
    /// <para>Expected outcome: Null without a model and a key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StandInSetup? StandIn() => _copy.StandIn;
}
