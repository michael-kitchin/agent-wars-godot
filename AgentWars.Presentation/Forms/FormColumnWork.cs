using System.Collections.Immutable;

namespace AgentWars.Presentation.Forms;

/// <summary>The widths of a form's columns while <see cref="FormColumnLayout"/> is still solving it.</summary>
/// <remarks>
/// <para>Purpose: Holds the label and kind widths of each pair column, places the columns from them, and shrinks or widens them one step at a time.</para>
/// <para>When to use: Only <see cref="FormColumnLayout"/> makes one, for one call of Solve.</para>
/// <para>Expected outcome: <see cref="Place"/> always answers from the widths as they stand.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class FormColumnWork
{
    private readonly FormLayoutRules _rules;
    private readonly int _pairCount;
    private readonly float[] _lead;
    private readonly float[] _tag;
    private readonly float[] _natural;
    private readonly bool[] _used;
    private readonly Dictionary<FieldKind, float>[] _base;
    private readonly float _self;

    /// <summary>The label column width of each pair column, as it stands.</summary>
    public float[] Label { get; }

    /// <summary>The kind widths of each pair column, as they stand.</summary>
    public Dictionary<FieldKind, float>[] Kinds { get; }

    /// <summary>Gathers the widest label, lead, tag and control of each kind in each pair column.</summary>
    /// <remarks>
    /// <para>Purpose: Starts every column at the width of its widest item.</para>
    /// <para>When to use: Once for each call of Solve.</para>
    /// <para>Expected outcome: Labels are clamped between their floor and the cap, and kind widths are the largest of their kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The rows and the rules.</param>
    public FormColumnWork(FormInput input)
    {
        _rules = input.Rules;
        _pairCount = input.PairsPerRow;
        _lead = new float[_pairCount];
        _tag = new float[_pairCount];
        _natural = new float[_pairCount];
        _used = new bool[_pairCount];
        _base = Enumerable.Range(0, _pairCount).Select(_ => new Dictionary<FieldKind, float>()).ToArray();
        foreach (FormRowSize row in input.Rows)
        {
            if (row.IsSelfLabelled)
            {
                _self = Math.Max(_self, row.ControlWidth);
                continue;
            }

            int p = row.Pair;
            _used[p] = true;
            _lead[p] = Math.Max(_lead[p], row.LeadWidth);
            _tag[p] = Math.Max(_tag[p], row.TagWidth);
            _natural[p] = Math.Max(_natural[p], row.LabelWidth);
            float width = row.Kind == FieldKind.List ? row.ControlWidth * _rules.ListShare : row.ControlWidth;
            _base[p][row.Kind] = Math.Max(_base[p].GetValueOrDefault(row.Kind), width);
        }

        // Like controls are one width in every pair column, so a list on the right is as wide as a list on the left.
        ShareKinds(_base, Math.Max);
        Label = _natural.Select(n => n == 0 ? 0 : Math.Clamp(n, Math.Min(_rules.LabelFloor, n), _rules.LabelCap)).ToArray();
        Kinds = _base.Select(d => new Dictionary<FieldKind, float>(d)).ToArray();
    }

    /// <summary>The width a label column may grow to: its widest label, or the cap.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds the balancing step.</para>
    /// <para>When to use: While widening a label column.</para>
    /// <para>Expected outcome: The smaller of the natural width and the cap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pair">The pair column.</param>
    public float LabelCeiling(int pair) => Math.Min(_natural[pair], _rules.LabelCap);

    /// <summary>Places every pair column from the widths as they stand.</summary>
    /// <remarks>
    /// <para>Purpose: Turns label, lead, tag and kind widths into x positions and the form's width.</para>
    /// <para>When to use: After any change of a width.</para>
    /// <para>Expected outcome: A pair column that holds no pair takes no room. A self-labelled check widens the form only when it runs past the last column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (ImmutableArray<FormPairColumn> Pairs, float Width) Place()
    {
        ImmutableArray<FormPairColumn>.Builder pairs = ImmutableArray.CreateBuilder<FormPairColumn>(_pairCount);
        float pairX = 0;
        for (int p = 0; p < _pairCount; p++)
        {
            if (p > 0 && _used[p])
            {
                pairX += _rules.PairGap;
            }

            float lead = _lead[p];
            float tag = _tag[p];
            float labelX = pairX + lead + (lead > 0 ? _rules.SideGap : 0);
            float tagX = labelX + Label[p] + (tag > 0 ? _rules.SideGap : 0);
            float controlX = tagX + tag + (Label[p] > 0 || tag > 0 ? _rules.Gap : 0);
            float controlWidth = Kinds[p].Count == 0 ? 0 : Kinds[p].Values.Max();
            FormPairColumn column = new(pairX, labelX, Label[p], tagX, controlX, Kinds[p].ToImmutableDictionary())
            {
                ControlColumnWidth = controlWidth,
            };
            pairs.Add(column);
            pairX = column.Right;
        }

        float width = Math.Max(pairs[^1].Right, pairs[0].ControlX + _self);
        return (pairs.MoveToImmutable(), width);
    }

    /// <summary>Widens the lists of a pair column by the room that is left over.</summary>
    /// <remarks>
    /// <para>Purpose: A form wider than its content gives the extra room to its drop-down lists, as the reference's selects fill their column.</para>
    /// <para>When to use: After the form has been shrunk and balanced to the room, for a form whose rules ask for it.</para>
    /// <para>Expected outcome: Every list width of the pair column grows by the extra, and no other kind changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pair">The pair column.</param>
    /// <param name="extra">The room that is left over.</param>
    /// <summary>Gives each kind one width in every pair column again.</summary>
    /// <remarks>
    /// <para>Purpose: A label that took room from its own pair's controls leaves that pair's controls narrower than the other's. The narrowest width then holds for every pair, so the form still fits.</para>
    /// <para>When to use: After the labels were balanced.</para>
    /// <para>Expected outcome: Every kind that stands in several pairs has the same width in each of them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ShareKinds() => ShareKinds(Kinds, Math.Min);

    public void GrowLists(int pair, float extra)
    {
        if (extra > 0 && Kinds[pair].ContainsKey(FieldKind.List))
        {
            Kinds[pair][FieldKind.List] += extra;
        }
    }

    /// <summary>Shrinks the label columns toward their floors, each in proportion to its room.</summary>
    /// <remarks>
    /// <para>Purpose: The first thing to give when the form is wider than the room.</para>
    /// <para>When to use: When the form is wider than its available width.</para>
    /// <para>Expected outcome: The labels give up to the excess, and stop at their floors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="excess">How much wider the form is than the room.</param>
    public void ShrinkLabels(float excess)
    {
        float[] room = Label.Select((w, p) => Math.Max(0, w - Math.Min(_rules.LabelFloor, _natural[p]))).ToArray();
        float total = room.Sum();
        if (total <= 0)
        {
            return;
        }

        float share = Math.Min(1f, excess / total);
        for (int p = 0; p < _pairCount; p++)
        {
            Label[p] -= room[p] * share;
        }
    }

    /// <summary>Scales every kind width by one factor that is never below the shrink limit.</summary>
    /// <remarks>
    /// <para>Purpose: The second thing to give when the form is still wider than the room.</para>
    /// <para>When to use: After <see cref="ShrinkLabels"/> when the form is still too wide.</para>
    /// <para>Expected outcome: Self-labelled checks never shrink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="excess">How much wider the form still is than the room.</param>
    public void ShrinkControls(float excess)
    {
        float sum = Kinds.Sum(k => k.Count == 0 ? 0 : k.Values.Max());
        if (sum <= 0)
        {
            return;
        }

        float factor = Math.Max(_rules.ControlShrink, 1f - excess / sum);
        for (int p = 0; p < _pairCount; p++)
        {
            foreach (FieldKind kind in _base[p].Keys.ToList())
            {
                Kinds[p][kind] = _base[p][kind] * factor;
            }
        }
    }

    /// <summary>Widens one label column by a step, taking the width from the room first and then from its controls.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a label take room from its controls so that it wraps to fewer lines.</para>
    /// <para>When to use: While a label of the pair column is taller than its control.</para>
    /// <para>Expected outcome: True when the step fitted under the available width, and false, with nothing changed, when it did not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pair">The pair column.</param>
    /// <param name="step">How much to widen.</param>
    /// <param name="available">The width on offer.</param>
    public bool Widen(int pair, float step, float available)
    {
        float oldLabel = Label[pair];
        float newLabel = Math.Min(oldLabel + step, LabelCeiling(pair));
        float delta = newLabel - oldLabel;
        if (delta <= 0.001f)
        {
            return false;
        }

        Dictionary<FieldKind, float> oldKinds = new(Kinds[pair]);
        float needed = delta - Math.Max(0, available - Place().Width);
        if (needed > 0 && !TakeFromControls(pair, needed))
        {
            return false;
        }

        Label[pair] = newLabel;
        if (Place().Width <= available + 0.01f)
        {
            return true;
        }

        Label[pair] = oldLabel;
        Kinds[pair] = oldKinds;
        return false;
    }

    private static void ShareKinds(Dictionary<FieldKind, float>[] widths, Func<float, float, float> pick)
    {
        if (widths.Length < 2)
        {
            return;
        }

        foreach (FieldKind kind in widths.SelectMany(d => d.Keys).Distinct().ToList())
        {
            float shared = widths.Where(d => d.ContainsKey(kind)).Select(d => d[kind]).Aggregate(pick);
            foreach (Dictionary<FieldKind, float> d in widths.Where(d => d.ContainsKey(kind)))
            {
                d[kind] = shared;
            }
        }
    }

    private bool TakeFromControls(int pair, float needed)
    {
        float widest = Kinds[pair].Count == 0 ? 0 : Kinds[pair].Values.Max();
        if (widest <= 0)
        {
            return false;
        }

        float factor = Math.Max(0f, (widest - needed) / widest);
        foreach (FieldKind kind in Kinds[pair].Keys.ToList())
        {
            Kinds[pair][kind] = Math.Max(_base[pair][kind] * _rules.ControlShrink, Kinds[pair][kind] * factor);
        }

        return true;
    }
}
