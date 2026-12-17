using AgentWars.Core.Battles.Beats;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>The texts that refuse a human's march.</summary>
/// <remarks>
/// <para>Purpose: Proves each block has the reference's sentence.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every block has its own text, and the reference's texts are kept word for word.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HumanMarchesTests
{
    /// <summary>Reads the text of each block.</summary>
    /// <remarks>
    /// <para>Purpose: A changed sentence would change what a player reads.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Eight different texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryBlockHasItsOwnText()
    {
        MovementBlock[] blocks = Enum.GetValues<MovementBlock>();
        string[] texts = [.. blocks.Select(HumanMarches.MessageOf)];

        Assert.Equal(texts.Length, texts.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal("Missiles cannot move.", HumanMarches.MessageOf(MovementBlock.MissileNoMarch));
        Assert.Equal("Air units cannot receive tactical march orders.", HumanMarches.MessageOf(MovementBlock.AirNoMarch));
        Assert.Equal("Only your tactical sub-units can receive march orders here.", HumanMarches.MessageOf(MovementBlock.NotOwned));
    }

    /// <summary>Plans no marches.</summary>
    /// <remarks>
    /// <para>Purpose: A party that does not march has nothing to refuse or clip.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The empty plan has no failure and no rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheEmptyPlanHasNoRows()
    {
        Assert.Null(HumanMarchPlan.Empty.Failure);
        Assert.Empty(HumanMarchPlan.Empty.Applied);
        Assert.Empty(HumanMarchPlan.Empty.Continuations);
        Assert.Empty(HumanMarchPlan.Empty.Legs);
    }
}
