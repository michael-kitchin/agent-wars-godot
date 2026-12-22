using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Presentation.Commanders;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The model list and the reasoning list of the commander popover.</summary>
/// <remarks>
/// <para>Purpose: Keeps the two lists, the models of the last load and each list's entries together, so the popover does not hold them.</para>
/// <para>When to use: Once for each commander popover, which adds <see cref="Model"/> and <see cref="Effort"/> to its layout.</para>
/// <para>Expected outcome: A pick raises the whole <see cref="CommanderChoice"/> through the callback given to the constructor.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CommanderModelPicker
{
    /// <summary>Gives the choice that the popover shows now.</summary>
    private readonly Func<CommanderChoice> _current;

    /// <summary>Raises a changed choice to the popover.</summary>
    private readonly Action<CommanderChoice> _emit;

    /// <summary>The models of the last good load.</summary>
    private ImmutableArray<OpenRouterModel> _models = [];

    /// <summary>The entries of the model list, in its order.</summary>
    private ImmutableArray<ModelChoice> _modelChoices = [];

    /// <summary>The entries of the reasoning list, in its order.</summary>
    private ImmutableArray<EffortChoice> _effortChoices = [];

    /// <summary>Makes the two lists.</summary>
    /// <param name="current">Gives the choice that the popover shows now.</param>
    /// <param name="emit">Raises a changed choice.</param>
    public CommanderModelPicker(Func<CommanderChoice> current, Action<CommanderChoice> emit)
    {
        _current = current;
        _emit = emit;
        Model = new OptionButton { Name = "Model", FocusMode = Control.FocusModeEnum.None, ClipText = true, FitToLongestItem = false, CustomMinimumSize = new Vector2(0f, 30f) };
        Model.ItemSelected += index => ChooseModel((int)index);
        Effort = new OptionButton { Name = "Reasoning", FocusMode = Control.FocusModeEnum.None, ClipText = true, FitToLongestItem = false, CustomMinimumSize = new Vector2(0f, 30f) };
        Effort.ItemSelected += index => ChooseEffort((int)index);
    }

    /// <summary>Raised after the reasoning list is refilled, so that the form around it can fit again.</summary>
    public event Action? EffortsFilled;

    /// <summary>The list of models, with the empty "select a model" entry first.</summary>
    public OptionButton Model { get; }

    /// <summary>The list of reasoning efforts that the chosen model allows.</summary>
    public OptionButton Effort { get; }

    /// <summary>Keeps the models of a load and rebuilds both lists.</summary>
    /// <param name="models">The models of the last good load.</param>
    public void SetModels(ImmutableArray<OpenRouterModel> models)
    {
        _models = models;
        FillModels();
    }

    /// <summary>Rebuilds the model list and selects the chosen model.</summary>
    /// <remarks>
    /// <para>Purpose: The list depends on the last load and the row's choice.</para>
    /// <para>When to use: When the view or the loaded models change.</para>
    /// <para>Expected outcome: The model list selects the choice, and the reasoning list is rebuilt for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void FillModels()
    {
        CommanderChoice choice = _current();
        _modelChoices = ModelChoices.List(_models, choice.ModelId);
        Model.Clear();
        int selected = 0;
        for (int index = 0; index < _modelChoices.Length; index++)
        {
            Model.AddItem(_modelChoices[index].Label, index);
            if (string.Equals(_modelChoices[index].Id, choice.ModelId ?? string.Empty, StringComparison.Ordinal))
            {
                selected = index;
            }
        }

        Model.Selected = selected;
        FillEfforts();
    }

    /// <summary>Rebuilds the reasoning list for the chosen model.</summary>
    /// <remarks>
    /// <para>Purpose: Only the efforts that the model allows can be picked.</para>
    /// <para>When to use: After the model list is rebuilt.</para>
    /// <para>Expected outcome: The list selects the chosen effort, or the model's default, and is disabled when the model has no choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void FillEfforts()
    {
        CommanderChoice choice = _current();
        EffortChoices choices = ModelChoices.Efforts(ChosenModel(choice), choice.Effort);
        _effortChoices = choices.Items;
        Effort.Clear();
        int selected = 0;
        for (int index = 0; index < _effortChoices.Length; index++)
        {
            Effort.AddItem(_effortChoices[index].Label, index);
            if (string.Equals(_effortChoices[index].Value, choices.Selected, StringComparison.Ordinal))
            {
                selected = index;
            }
        }

        Effort.Selected = selected;
        Effort.Disabled = !choices.Enabled;
        EffortsFilled?.Invoke();
    }

    /// <summary>Finds the loaded model that the choice names.</summary>
    private OpenRouterModel? ChosenModel(CommanderChoice choice) =>
        choice.ModelId is { Length: > 0 } id ? _models.FirstOrDefault(candidate => string.Equals(candidate.Id, id, StringComparison.Ordinal)) : null;

    /// <summary>Raises the choice with the picked model.</summary>
    /// <remarks>
    /// <para>Purpose: A new model drops the old effort.</para>
    /// <para>When to use: When an entry of the model list is picked.</para>
    /// <para>Expected outcome: The choice is raised with the model's ID, or none for the empty entry, and no effort.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ChooseModel(int index)
    {
        string id = _modelChoices[index].Id;
        _emit(_current() with { ModelId = id.Length > 0 ? id : null, Effort = null });
    }

    /// <summary>Raises the choice with the picked effort.</summary>
    /// <remarks>
    /// <para>Purpose: Stores no effort when the model's default is picked, so the default follows the model.</para>
    /// <para>When to use: When an entry of the reasoning list is picked.</para>
    /// <para>Expected outcome: The choice is raised with the effort, or with none for the default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ChooseEffort(int index)
    {
        CommanderChoice choice = _current();
        string picked = _effortChoices[index].Value;
        bool isDefault = string.Equals(picked, ModelChoices.Efforts(ChosenModel(choice), null).Selected, StringComparison.Ordinal);
        _emit(choice with { Effort = picked.Length == 0 || isDefault ? null : picked });
    }
}
