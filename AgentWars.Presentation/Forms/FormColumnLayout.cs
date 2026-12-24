using System.Collections.Immutable;

namespace AgentWars.Presentation.Forms;

/// <summary>Solves the columns of a form of labels and controls.</summary>
/// <remarks>
/// <para>Purpose: Decides every width and offset of a form, so that labels and controls line up in orderly columns: each control column is as wide as its widest item, controls of one kind share one width, labels are left-aligned and wrap, and a label's first line sits level with its control's text.</para>
/// <para>When to use: The client's form container calls <see cref="Solve"/> on each layout pass, and the tests call it with fake measurements.</para>
/// <para>Expected outcome: A <see cref="FormLayout"/> that holds the columns and one place for each input row. When the available width is too small, labels give up room first, then controls, and when a label would be taller than its control it takes room back from the controls.</para>
/// <para>Exceptions: Solve throws <see cref="ArgumentOutOfRangeException"/> for a bad number of pairs per row or a bad pair index, and <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
public static class FormColumnLayout
{
    private const float BalanceStep = 4f;

    /// <summary>Lays out one form.</summary>
    /// <remarks>
    /// <para>Purpose: The whole model, in the order: gather, start the labels, place, shrink to the room, balance, place the rows.</para>
    /// <para>When to use: On every layout pass.</para>
    /// <para>Expected outcome: Controls never stretch past their kind width, except read-only values, which take the whole control column. A form that cannot fit stays too wide for its container to clip.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> when <c>PairsPerRow</c> is not 1 or 2, a row's pair is not below it, or a self-labelled row's pair is not 0. <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="input">The measured rows, the room and the rules.</param>
    /// <param name="measure">The label measure.</param>
    public static FormLayout Solve(FormInput input, ILabelMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(measure);
        Validate(input);
        FormColumnWork work = new(input);
        if (input.Rows.IsEmpty)
        {
            (ImmutableArray<FormPairColumn> emptyPairs, _) = work.Place();
            return new FormLayout(emptyPairs, ImmutableArray<FormRowPlace>.Empty, 0f);
        }

        if (input.Available is float available)
        {
            ShrinkToFit(work, available);
            Balance(work, input, measure, available);
            work.ShareKinds();
            if (input.Rules.ListsFillRoom && input.PairsPerRow == 1)
            {
                work.GrowLists(0, available - work.Place().Width);
            }
        }

        (ImmutableArray<FormPairColumn> pairs, float width) = work.Place();
        return new FormLayout(pairs, PlaceRows(work, input, measure), width);
    }

    private static void Validate(FormInput input)
    {
        if (input.PairsPerRow is not (1 or 2))
        {
            throw new ArgumentOutOfRangeException(nameof(input), "A form takes one or two pairs per row.");
        }

        foreach (FormRowSize row in input.Rows)
        {
            if (row.Pair < 0 || row.Pair >= input.PairsPerRow || (row.IsSelfLabelled && row.Pair != 0))
            {
                throw new ArgumentOutOfRangeException(nameof(input), "A row's pair is out of range.");
            }
        }
    }

    private static void ShrinkToFit(FormColumnWork work, float available)
    {
        float excess = work.Place().Width - available;
        if (excess <= 0)
        {
            return;
        }

        work.ShrinkLabels(excess);
        excess = work.Place().Width - available;
        if (excess > 0)
        {
            work.ShrinkControls(excess);
        }
    }

    private static void Balance(FormColumnWork work, FormInput input, ILabelMeasure measure, float available)
    {
        for (int pair = 0; pair < input.PairsPerRow; pair++)
        {
            while (work.Label[pair] < work.LabelCeiling(pair) && AnyRowTooTall(work, input, measure, pair)
                && work.Widen(pair, BalanceStep, available))
            {
            }
        }
    }

    private static bool AnyRowTooTall(FormColumnWork work, FormInput input, ILabelMeasure measure, int pair)
    {
        for (int i = 0; i < input.Rows.Length; i++)
        {
            FormRowSize row = input.Rows[i];
            if (row.IsSelfLabelled || row.Pair != pair)
            {
                continue;
            }

            int fits = Math.Max(1, (int)Math.Floor((row.ControlHeight + 0.5f) / measure.LineHeight(i)));
            if (measure.LinesAt(i, work.Label[pair]) > fits)
            {
                return true;
            }
        }

        return false;
    }

    private static ImmutableArray<FormRowPlace> PlaceRows(FormColumnWork work, FormInput input, ILabelMeasure measure)
    {
        ImmutableArray<FormRowPlace>.Builder places = ImmutableArray.CreateBuilder<FormRowPlace>(input.Rows.Length);
        ImmutableArray<FormPairColumn> columns = work.Place().Pairs;
        for (int i = 0; i < input.Rows.Length; i++)
        {
            FormRowSize row = input.Rows[i];
            float lineHeight = measure.LineHeight(i);
            int lines = row.IsSelfLabelled ? 0 : measure.LinesAt(i, work.Label[row.Pair]);
            float top = row.IsSelfLabelled ? 0 : Math.Max(0, (row.ControlHeight - lineHeight) / 2);
            float height = Math.Max(row.ControlHeight, top + lines * lineHeight);
            // Read-only text has no box to match, so it may use the whole control column before it ends in an ellipsis.
            // A text field and a list fill the column too, so that every field ends where the widest row ends, as in the reference.
            // With two pairs a list keeps the width that lists share across both, so the lists of either side stay alike.
            bool fills = row.Kind is FieldKind.Value or FieldKind.Text || (row.Kind is FieldKind.List && input.PairsPerRow == 1);
            float controlWidth = row.IsSelfLabelled ? row.ControlWidth
                : fills ? columns[row.Pair].ControlColumnWidth
                : work.Kinds[row.Pair][row.Kind];
            places.Add(new FormRowPlace(i, top, lines, controlWidth, height));
        }

        return places.MoveToImmutable();
    }
}
