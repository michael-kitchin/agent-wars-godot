namespace AgentWars.Godot.Terrain;

/// <summary>The names by which other layers find a coin stack's parts.</summary>
/// <remarks>
/// <para>Purpose: The build markers cut the coins out of themselves (<see cref="Chrome.CoinMask"/>), and read a stack's parts by these names, so the names live in one place.</para>
/// <para>When to use: By <see cref="CoinStack"/> when it makes the parts, and by the mask when it reads them.</para>
/// <para>Expected outcome: Constant names.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CoinNodes
{
    /// <summary>The group that every coin stack's root joins.</summary>
    public const string Group = "UnitCoins";

    /// <summary>The stem's foot on the ground.</summary>
    public const string Foot = "Foot";

    /// <summary>The type symbol on the top coin's face, which marks the top coin's center.</summary>
    public const string Symbol = "Symbol";

    /// <summary>The count badge of a pile.</summary>
    public const string Badge = "Badge";
}
