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
    /// <para>Purpose: Shows whose units the stack holds, in the owner's map color or the grey of a mixed stack.</para>
    /// <para>When to use: Set by <see cref="CoinLooks"/> and <see cref="TokenLayer"/>; read by <see cref="CoinStack.Set"/>, which also colors the coin's edge and stem with it.</para>
    /// <para>Expected outcome: An opaque color; the stack's transparency comes from <see cref="Alpha"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RgbColor Body { get; init; }

    /// <summary>The color of the coin's rim.</summary>
    /// <remarks>
    /// <para>Purpose: Frames the face: white for a side, or Neutral's text color so its coins read apart.</para>
    /// <para>When to use: Set by <see cref="CoinLooks"/> and <see cref="TokenLayer"/>; read by <see cref="CoinStack.Set"/>, which uses the lit rim material when lit rims are on.</para>
    /// <para>Expected outcome: An opaque color; the stack's transparency comes from <see cref="Alpha"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RgbColor Rim { get; init; }

    /// <summary>The name of the unit symbol's picture.</summary>
    /// <remarks>
    /// <para>Purpose: Says what kind of unit tops the stack, or that its types are mixed.</para>
    /// <para>When to use: Set by <see cref="CoinLooks"/> and <see cref="TokenLayer"/>; read by <see cref="CoinStack.Set"/>, which picks the symbol and relief pictures by it.</para>
    /// <para>Expected outcome: A name from <see cref="UnitCoinKit.NameOf"/>, or <c>mixed</c>, which draws at half size and never mirrors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Symbol { get; init; }

    /// <summary>The color of the unit symbol and its relief.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the symbol readable on the face: white for a side, Neutral's text color for Neutral, and dark grey on a mixed stack.</para>
    /// <para>When to use: Set by <see cref="CoinLooks"/> and <see cref="TokenLayer"/>; read by <see cref="CoinStack.Set"/>.</para>
    /// <para>Expected outcome: An opaque color; the stack's transparency comes from <see cref="Alpha"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RgbColor Glyph { get; init; }

    /// <summary>Whether the unit symbol is drawn facing the other way.</summary>
    /// <remarks>
    /// <para>Purpose: Faces the symbols of an AI side or of Neutral the other way, as the board decides for each owner.</para>
    /// <para>When to use: Set by <see cref="CoinLooks"/> from the board's mirroring of the owner, and false for a mixed stack; read by <see cref="CoinStack.Set"/>.</para>
    /// <para>Expected outcome: True flips the symbol and its relief, except for the mixed symbol.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Mirror { get; init; }

    /// <summary>How opaque the coins are.</summary>
    /// <remarks>
    /// <para>Purpose: Fades a stack that is only remembered from last sight, one that is fading out, or a lost coin.</para>
    /// <para>When to use: Set by <see cref="CoinLooks"/> from the caller's alpha or a last-seen group's opacity, and 1 by <see cref="TokenLayer"/>; read by <see cref="CoinStack.Set"/> for every material.</para>
    /// <para>Expected outcome: From 0, invisible, to 1, fully opaque.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required float Alpha { get; init; }

    /// <summary>How many coins the stack draws.</summary>
    /// <remarks>
    /// <para>Purpose: Shows at a glance whether the hex holds one unit or several.</para>
    /// <para>When to use: Set by <see cref="CoinLooks"/> and <see cref="TokenLayer"/>; read by <see cref="CoinStack.Set"/>, which shows that many coins and puts the symbol on the top one.</para>
    /// <para>Expected outcome: From 1 to <see cref="CoinStack.MaxCoins"/>; a last-seen group always draws 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Coins { get; init; }

    /// <summary>The number of units that the badge shows.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the exact number of units in the stack, which the coins alone only hint at.</para>
    /// <para>When to use: Set by <see cref="CoinLooks"/> and <see cref="TokenLayer"/>; read by <see cref="CoinStack.Set"/>, which writes it on the badge.</para>
    /// <para>Expected outcome: The number of units; the badge shows only when it is more than 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Count { get; init; }

    /// <summary>Whether the credits sign shows above the stack.</summary>
    /// <remarks>
    /// <para>Purpose: Marks a stack that holds a mercenary.</para>
    /// <para>When to use: Set by <see cref="CoinLooks"/> from the pile's units, and false for a last-seen group and in <see cref="TokenLayer"/>; read by <see cref="CoinStack.Set"/>.</para>
    /// <para>Expected outcome: True shows the sign above the top coin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Hired { get; init; }
}
