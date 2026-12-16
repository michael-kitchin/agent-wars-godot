using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Selection;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Checks the click rules of the build selection.</summary>
/// <remarks>
/// <para>Purpose: The reference selects one build hex on a plain click and toggles hexes on Shift-click.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The steps and the selection follow processBuildEntryClick.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BuildSelectionTests
{
    /// <summary>Makes a hex from a short name.</summary>
    /// <remarks>
    /// <para>Purpose: The tests need a few distinct hexes.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="last">The last digit of the hex's index.</param>
    private static HexCell Hex(char last) => HexCell.TryParse("831f9" + last + "fffffffff")!.Value;

    /// <summary>Says that every hex is a build hex.</summary>
    /// <remarks>
    /// <para>Purpose: The default for the tests.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: True.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    private static bool All(HexCell cell) => true;

    /// <summary>A plain click selects the hex and shows its popup.</summary>
    /// <remarks>
    /// <para>Purpose: The reference makes it the only selected hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A one-hex step for the clicked hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlainClickSelectsOneHexAndOpensItsPopup()
    {
        var selection = new BuildSelection();
        BuildStep step = selection.Click(Hex('a'), false, false, All);
        Assert.Equal(BuildStepKind.OneHex, step.Kind);
        Assert.Equal(Hex('a'), step.Anchor);
        Assert.Equal([Hex('a')], selection.Hexes);
        BuildStep other = selection.Click(Hex('b'), false, true, All);
        Assert.Equal([Hex('b')], other.Hexes);
    }

    /// <summary>A plain click on the hex whose popup is open closes it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference toggles the single popup.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A close step and an empty selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASecondPlainClickOnTheOpenHexClosesIt()
    {
        var selection = new BuildSelection();
        selection.Click(Hex('a'), false, false, All);
        BuildStep step = selection.Click(Hex('a'), false, true, All);
        Assert.Equal(BuildStepKind.Close, step.Kind);
        Assert.Empty(selection.Hexes);
        Assert.Null(selection.PopupHex);
    }

    /// <summary>Shift on a second hex opens the multi-hex popup seeded by the first.</summary>
    /// <remarks>
    /// <para>Purpose: The template comes from the hex whose popup was open.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A many-hex step with the first hex as the seed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShiftAddsASecondHexAndSeedsTheTemplate()
    {
        var selection = new BuildSelection();
        selection.Click(Hex('a'), false, false, All);
        BuildStep step = selection.Click(Hex('b'), true, true, All);
        Assert.Equal(BuildStepKind.ManyHexes, step.Kind);
        Assert.Equal(Hex('a'), step.Seed);
        Assert.Null(step.Joined);
        Assert.Equal([Hex('a'), Hex('b')], selection.Hexes);
        BuildStep third = selection.Click(Hex('c'), true, true, All);
        Assert.Null(third.Seed);
        Assert.Equal(Hex('c'), third.Joined);
    }

    /// <summary>Shift on a selected hex drops it, and one hex left uses the single popup.</summary>
    /// <remarks>
    /// <para>Purpose: The reference anchors on the last remaining hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A one-hex step for the remaining hex, and a close when none remains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShiftOnASelectedHexRemovesItAndFallsBackToOne()
    {
        var selection = new BuildSelection();
        selection.Click(Hex('a'), false, false, All);
        selection.Click(Hex('b'), true, true, All);
        BuildStep step = selection.Click(Hex('b'), true, true, All);
        Assert.Equal(BuildStepKind.OneHex, step.Kind);
        Assert.Equal(Hex('a'), step.Anchor);
        Assert.Equal(BuildStepKind.Close, selection.Click(Hex('a'), true, true, All).Kind);
    }

    /// <summary>Shift needs every hex to be a build hex.</summary>
    /// <remarks>
    /// <para>Purpose: A hire hex is never part of a selection of two or more.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A one-hex step that replaces the selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShiftOnAHexThatIsNotABuildHexActsAsAPlainClick()
    {
        var selection = new BuildSelection();
        selection.Click(Hex('a'), false, false, All);
        BuildStep step = selection.Click(Hex('b'), true, true, cell => cell == Hex('a'));
        Assert.Equal(BuildStepKind.OneHex, step.Kind);
        Assert.Equal([Hex('b')], selection.Hexes);
    }

    /// <summary>A hex that the seat loses leaves the selection.</summary>
    /// <remarks>
    /// <para>Purpose: The popup closes when nothing is left to edit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null while every hex stays, and a close step once the only hex is lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PruneClosesThePopupWhenTheSelectedHexIsLost()
    {
        var selection = new BuildSelection();
        selection.Click(Hex('a'), false, false, All);
        Assert.Null(selection.Prune(All));
        Assert.Equal(BuildStepKind.Close, selection.Prune(cell => false)!.Kind);
        Assert.Empty(selection.Hexes);
    }

    /// <summary>Losing one of two selected hexes leaves the single popup of the other.</summary>
    /// <remarks>
    /// <para>Purpose: The reference anchors on the remaining hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A one-hex step for the hex that stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PruneKeepsTheRemainingHexesAndReturnsToOneWhenOneIsLeft()
    {
        var selection = new BuildSelection();
        selection.Click(Hex('a'), false, false, All);
        selection.Click(Hex('b'), true, true, All);
        BuildStep step = selection.Prune(cell => cell == Hex('a'))!;
        Assert.Equal(BuildStepKind.OneHex, step.Kind);
        Assert.Equal(Hex('a'), step.Anchor);
        Assert.Equal([Hex('a')], selection.Hexes);
    }

    /// <summary>Choosing hexes gives the step that a list needs.</summary>
    /// <remarks>
    /// <para>Purpose: The Build tab picks hexes without marker clicks.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: None closes, one opens the single popup, and several open the multi-hex popup seeded on the first hex, with repeats dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChooseGivesCloseOneHexAndManyHexesSteps()
    {
        var selection = new BuildSelection();
        Assert.Equal(BuildStepKind.Close, selection.Choose([]).Kind);
        BuildStep one = selection.Choose([Hex('a')]);
        Assert.Equal(BuildStepKind.OneHex, one.Kind);
        Assert.Equal(Hex('a'), one.Anchor);
        Assert.Equal(Hex('a'), selection.PopupHex);
        BuildStep many = selection.Choose([Hex('c'), Hex('a'), Hex('c'), Hex('b')]);
        Assert.Equal(BuildStepKind.ManyHexes, many.Kind);
        Assert.Equal([Hex('c'), Hex('a'), Hex('b')], selection.Hexes);
        Assert.Equal(Hex('c'), many.Anchor);
        Assert.Equal(Hex('c'), many.Seed);
        Assert.Null(many.Joined);
    }
}
