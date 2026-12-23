using AgentWars.Presentation.Map;

namespace AgentWars.Godot.Terrain;

/// <summary>How one coin stack looks.</summary>
/// <remarks>
/// <para>Purpose: Groups the facts that a stack copies from a pile.</para>
/// <para>When to use: By <see cref="CoinStack.Set"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal readonly record struct CoinLook
{
    /// <summary>The color of the coin's face.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the color of the coin's face.</para>
    /// <para>When to use: Set it when a <see cref="CoinLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RgbColor Body { get; init; }

    /// <summary>The color of the rim.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the color of the rim.</para>
    /// <para>When to use: Set it when a <see cref="CoinLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RgbColor Rim { get; init; }

    /// <summary>The symbol's picture name.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the symbol's picture name.</para>
    /// <para>When to use: Set it when a <see cref="CoinLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Symbol { get; init; }

    /// <summary>The color of the symbol.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the color of the symbol.</para>
    /// <para>When to use: Set it when a <see cref="CoinLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RgbColor Glyph { get; init; }

    /// <summary>Whether the symbol faces the other way.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the symbol faces the other way.</para>
    /// <para>When to use: Set it when a <see cref="CoinLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Mirror { get; init; }

    /// <summary>How solid the coin is.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how solid the coin is.</para>
    /// <para>When to use: Set it when a <see cref="CoinLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required float Alpha { get; init; }

    /// <summary>How many coins to show.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how many coins to show.</para>
    /// <para>When to use: Set it when a <see cref="CoinLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Coins { get; init; }

    /// <summary>The count for the _badge.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the count for the _badge.</para>
    /// <para>When to use: Set it when a <see cref="CoinLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Count { get; init; }

    /// <summary>Whether the credits sign shows.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the credits sign shows.</para>
    /// <para>When to use: Set it when a <see cref="CoinLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Hired { get; init; }
}
