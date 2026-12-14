namespace AgentWars.Core.Briefings.Options;

/// <summary>Where a target hex lies in relation to the enemy homeland.</summary>
public enum OptionBucket
{
    /// <summary>The hex is in an enemy home region.</summary>
    Homeland = 0,

    /// <summary>The hex is among those nearest to an enemy home region.</summary>
    Nearest = 1,

    /// <summary>Any other hex.</summary>
    Other = 2,
}
