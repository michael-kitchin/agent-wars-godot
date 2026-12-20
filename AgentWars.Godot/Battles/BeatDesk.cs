namespace AgentWars.Godot.Battles;

/// <summary>What this client has already said about the beat that is on screen.</summary>
/// <remarks>
/// <para>Purpose: Holds whether Ready or Exit Battle was sent, which beat the automatic Ready answered, and how long this beat has been planned, so the battle host keeps no flags of its own.</para>
/// <para>When to use: One for each <see cref="BattleHost"/>.</para>
/// <para>Expected outcome: Every member starts clear, and <see cref="Reset"/> clears them when a battle closes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BeatDesk
{
    /// <summary>Whether this client sent Exit Battle.</summary>
    public bool ExitSent { get; set; }

    /// <summary>Whether this client pressed Ready for the beat on screen.</summary>
    public bool Pressed { get; set; }

    /// <summary>The battle and beat that the automatic Ready answered, or null.</summary>
    public (string BattleId, int Beat)? Asked { get; set; }

    /// <summary>The seconds that the beat on screen has been planned.</summary>
    public double Planning { get; set; }

    /// <summary>Clears everything for the next battle.</summary>
    /// <remarks>
    /// <para>Purpose: A closed battle leaves nothing behind.</para>
    /// <para>When to use: When a battle closes.</para>
    /// <para>Expected outcome: Exit, Ready and the automatic answer are clear. The planning time is left to the next beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reset()
    {
        ExitSent = false;
        Pressed = false;
        Asked = null;
    }
}
