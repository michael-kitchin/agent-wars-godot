using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Views;

/// <summary>One cell of a battle's area, as a client draws it.</summary>
/// <remarks>
/// <para>Purpose: Carries what the picture of a battle needs for a cell, in plain values that a message holds.</para>
/// <para>When to use: Inside a <see cref="BattleView"/>.</para>
/// <para>Expected outcome: The cell's code, terrain and features. Road and rail sides are empty for a cell with no line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The cell.</param>
/// <param name="Code">The cell's code in the battle, which orders and models name it by.</param>
/// <param name="Terrain">The cell's terrain.</param>
/// <param name="IsCore">Whether the cell is in the core of the area and not its margin.</param>
/// <param name="Road">The sides that a road leaves by, or empty.</param>
/// <param name="Rail">The sides that a railway leaves by, or empty.</param>
public sealed record BattleCellView(HexCell Cell, string Code, TerrainKind Terrain, bool IsCore, ImmutableArray<bool> Road, ImmutableArray<bool> Rail)
{
    /// <summary>Tells whether the cell is a seaport.</summary>
    public bool Seaport { get; init; }

    /// <summary>Tells whether the cell is an airport.</summary>
    public bool Airport { get; init; }

    /// <summary>Tells whether the cell is urban.</summary>
    public bool Urban { get; init; }

    /// <summary>Tells whether the cell is rubble.</summary>
    public bool Rubble { get; init; }

    /// <summary>The side that fortified the cell, or null.</summary>
    public Owner? Fortified { get; init; }
}

/// <summary>One sub-unit of a battle, as a client draws it.</summary>
/// <remarks>
/// <para>Purpose: A battle shows every sub-unit of both sides.</para>
/// <para>When to use: Inside a <see cref="BattleView"/>.</para>
/// <para>Expected outcome: The sub-unit's identity, side, kind and place.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The sub-unit's ID in text.</param>
/// <param name="Owner">The side that owns it.</param>
/// <param name="Type">Its kind.</param>
/// <param name="Cell">The cell it stands on.</param>
public sealed record BattleUnitView(string Id, Owner Owner, UnitType Type, HexCell Cell)
{
    /// <summary>The ID of the sub-unit that carries it, or null.</summary>
    public string? EmbarkedOn { get; init; }

    /// <summary>Tells whether it is a mercenary.</summary>
    public bool IsMercenary { get; init; }

    /// <summary>The steps that it has lost to hits, which every viewer of the sub-unit sees.</summary>
    public int StepsLost { get; init; }
}

/// <summary>A battle as a party, or a watcher who sees its hex, sees it.</summary>
/// <remarks>
/// <para>Purpose: Inside a battle there is no fog, so the view holds every cell and every sub-unit. The commander's own view in <c>AgentWars.Core.Battles.Tools</c> reads the state and cannot be sent, and this record can.</para>
/// <para>When to use: Built by <see cref="BattleViews"/> and sent by the host with each beat.</para>
/// <para>Expected outcome: The same value for every viewer who may see the battle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The battle's ID in text.</param>
/// <param name="Hex">The strategic hex that the battle is fought on.</param>
/// <param name="StrategicTurn">The strategic turn it began in.</param>
/// <param name="Beat">The beat to be played next.</param>
/// <param name="Lead">The lead party.</param>
/// <param name="Opposing">The opposing party.</param>
/// <param name="Shape">Whether the battle is between two sides or has a human.</param>
/// <param name="Cells">Every cell of the area, in the area's order.</param>
/// <param name="Units">Every sub-unit.</param>
public sealed record BattleView(string Id, HexCell Hex, int StrategicTurn, int Beat, Owner Lead, Owner Opposing, BattleShape Shape, ImmutableArray<BattleCellView> Cells, ImmutableArray<BattleUnitView> Units)
{
    /// <summary>How many quiet beats have passed in a row, or null when the battle does not count them.</summary>
    public int? QuietBeatStreak { get; init; }

    /// <summary>Why the battle ended, or null while it goes on.</summary>
    public BattleEndReason? EndReason { get; init; }
}

/// <summary>What a watcher who cannot see a battle's hex learns of it.</summary>
/// <remarks>
/// <para>Purpose: That a battle is fought, between which sides and on which continents, and that it ended. The sides are public. Nothing else is.</para>
/// <para>When to use: Built by <see cref="BattleViews"/> for a viewer who is no party and does not see the hex.</para>
/// <para>Expected outcome: No hex, unit, beat or result.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Lead">The lead party.</param>
/// <param name="Opposing">The opposing party.</param>
/// <param name="Continents">The continent names of the hex, in the order that a turn's unseen battles give them.</param>
/// <param name="Ended">Whether the battle has ended.</param>
public sealed record BattleNotice(Owner Lead, Owner Opposing, ImmutableArray<string> Continents, bool Ended)
{
    /// <summary>Why the battle ended, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a watcher who saw the battle say how it ended.</para>
    /// <para>When to use: Read on a notice with <see cref="Ended"/> set.</para>
    /// <para>Expected outcome: Null while the battle runs, null when it ended without a beat, null for a viewer who does not see the hex, and null for a battle with a human party unless the engine gave a reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleEndReason? EndReason { get; init; }

    /// <summary>The side that holds the hex after an elimination, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A watcher with fog may see none of the winner's units, so it must not work the winner out from what is on screen.</para>
    /// <para>When to use: Read together with <see cref="EndReason"/>.</para>
    /// <para>Expected outcome: Set only with <see cref="BattleEndReason.Elimination"/>, so that a watcher reads the right winner without learning of hidden units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Owner? Winner { get; init; }

    /// <summary>The strategic units the battle destroyed, as far as the viewer may be told.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a client write the turn report's "destroyed in battle" line. A viewer that sees the hex gets every unit, any other viewer only its own.</para>
    /// <para>When to use: Read on a notice with <see cref="Ended"/> set.</para>
    /// <para>Expected outcome: Empty until the battle ends, and empty when it destroyed nothing that the viewer may know.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<DestroyedBattleUnit> Destroyed { get; init; } = [];
}

/// <summary>A strategic unit that a tactical battle destroyed, as a client is told of it.</summary>
/// <remarks>
/// <para>Purpose: The facts the client needs to write the reference's "destroyed in battle" sentence, with no unit state.</para>
/// <para>When to use: In <see cref="BattleNotice.Destroyed"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The strategic unit's id.</param>
/// <param name="Owner">The side that owned it.</param>
/// <param name="Type">Its type.</param>
/// <param name="Name">Its base display name, with no side prefix.</param>
public sealed record DestroyedBattleUnit(UnitId Id, Owner Owner, UnitType Type, string Name);

/// <summary>What the match view says of the battle in progress.</summary>
/// <remarks>
/// <para>Purpose: Every seat's strategic view names the sides of a battle, which are public, and the hex only for a seat that sees it.</para>
/// <para>When to use: In <see cref="MatchView.ActiveBattle"/>.</para>
/// <para>Expected outcome: The parties for everyone and the hex for a seat that sees it or fights in it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Lead">The lead party.</param>
/// <param name="Opposing">The opposing party.</param>
/// <param name="Hex">The hex, or null for a seat that does not see it.</param>
public sealed record ActiveBattle(Owner Lead, Owner Opposing, HexCell? Hex);
