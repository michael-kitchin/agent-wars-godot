namespace AgentWars.Presentation.Playback;

/// <summary>The tag at the start of a dice chip row.</summary>
/// <remarks>
/// <para>Purpose: Names what the dice of a row were for: ATK, DEF, RET or AA.</para>
/// <para>When to use: In <see cref="DiceChipRow.Tag"/>.</para>
/// <para>Expected outcome: One of four values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum DiceTag
{
    /// <summary>An attack: air strike, ranged or melee.</summary>
    Atk,

    /// <summary>A melee defense.</summary>
    Def,

    /// <summary>The return fire of a ranged target.</summary>
    Ret,

    /// <summary>Anti-air fire, or counter-fire at a strike on infrastructure.</summary>
    Aa,
}
