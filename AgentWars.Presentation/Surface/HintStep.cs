namespace AgentWars.Presentation.Surface;

/// <summary>What one level does to the models of one kind.</summary>
/// <remarks>
/// <para>Purpose: A higher level has more, taller or wider models.</para>
/// <para>When to use: Returned by <see cref="HintKinds.StepOf"/>.</para>
/// <para>Expected outcome: An immutable value of three factors on the kind's own numbers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="CountShare">The factor on the models in a hex.</param>
/// <param name="HeightShare">The factor on a model's height.</param>
/// <param name="WidthShare">The factor on a model's footprint.</param>
public readonly record struct HintStep(double CountShare, double HeightShare, double WidthShare);
