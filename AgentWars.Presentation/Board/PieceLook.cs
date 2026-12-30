using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Board;

/// <summary>How one hovering piece looks.</summary>
/// <remarks>
/// <para>Purpose: The facts that a drawn piece copies from a pile, a last-seen group or a lost unit.</para>
/// <para>When to use: Made by <see cref="PieceLooks"/> and applied by the client's piece node.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public readonly record struct PieceLook
{
    /// <summary>The color of the layers, tabs, stalk and foot: the owner's map color, Neutral's near black or the gray of a mixed pile.</summary>
    public required RgbColor Body { get; init; }

    /// <summary>The color of the rings, the symbol, the count and the marker characters.</summary>
    public required RgbColor Trim { get; init; }

    /// <summary>The name of the symbol's picture.</summary>
    public required string Symbol { get; init; }

    /// <summary>Whether the symbol faces the other way, as an AI side's and Neutral's do. The mixed symbol never does.</summary>
    public required bool Mirror { get; init; }

    /// <summary>How opaque the whole piece is, from 0 to 1.</summary>
    public required float Alpha { get; init; }

    /// <summary>How many units the piece stands for, which sets its layers and its count tab.</summary>
    public required int Count { get; init; }

    /// <summary>Whether the piece holds a mercenary, which its marker tab shows.</summary>
    public required bool Hired { get; init; }

    /// <summary>Gets the cracked layers, or null for a piece with none, as remembered and battle pieces are.</summary>
    public PileDamage? Damage { get; init; }
}
