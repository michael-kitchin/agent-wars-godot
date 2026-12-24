using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Builds the row of one side on the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: Holds the row's controls apart from <see cref="LobbyScreen"/>, which draws the rest of the screen.</para>
/// <para>When to use: <see cref="LobbyScreen"/> calls <see cref="Build"/> once for each side.</para>
/// <para>Expected outcome: A row that asks the screen to show the model that each choice gives.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LobbySideRow
{
    /// <summary>Adds the row of one side.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's flag, Human or AI, a home dropdown and a randomize button, and for an AI side the commander button under them.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A home choice that the model accepts or ignores.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="row">The row.</param>
    /// <param name="index">The row's index.</param>
    /// <param name="use">Shows the model that a choice gives.</param>
    /// <param name="commanders">Makes the commander button of an AI row.</param>
    internal static VBoxContainer Build(LobbyModel model, LobbyRow row, int index, Action<LobbyModel> use, LobbyCommanders commanders)
    {
        var line = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 30f) };
        line.AddThemeConstantOverride("separation", 6);
        var badge = new SeatBadge();
        badge.Show(row.Number);
        line.AddChild(badge);
        line.AddChild(new Label { Text = model.NameOf(row), CustomMinimumSize = new Vector2(76f, 0f) });
        var homes = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, FitToLongestItem = false, ClipText = true };
        ImmutableArray<HomeChoice> choices = model.HomeChoices(index);
        for (int item = 0; item < choices.Length; item++)
        {
            homes.AddItem(choices[item].Text, item);
            homes.SetItemDisabled(item, choices[item].IsTaken);
            if (string.Equals(choices[item].Home.Id, row.HomeId, StringComparison.Ordinal))
            {
                homes.Selected = item;
            }
        }

        homes.ItemSelected += item => use(model.SetHome(index, choices[(int)item].Home.Id));
        line.AddChild(homes);
        Button random = LobbyParts.Action("\u21bb", true, () => use(model.Randomize(index, count => System.Security.Cryptography.RandomNumberGenerator.GetInt32(count))));
        random.CustomMinimumSize = new Vector2((float)ChromeMetrics.ButtonSide, (float)ChromeMetrics.ButtonSide);
        random.SetTip("Pick a home at random");
        line.AddChild(random);
        if (row.Kind != SeatKind.Human && index == model.Rows.Length - 1)
        {
            Button remove = LobbyParts.Action(string.Empty, model.Rows.Length > LobbyModel.MinSides, () => use(model.RemoveSide()));
            remove.Icon = ChromeIcons.Cross;
            remove.IconAlignment = HorizontalAlignment.Center;
            foreach ((string state, RgbColor fill) in new[] { ("normal", ChromeColors.ButtonFace), ("focus", ChromeColors.ButtonFace), ("hover", ChromeColors.ButtonHover), ("pressed", ChromeColors.ButtonHover), ("disabled", ChromeColors.ButtonDisabled) })
            {
                remove.AddThemeStyleboxOverride(state, ChromeTheme.PaddedButtonBox(fill, 0, 0));
            }

            // The icon takes no padding, so the square is exactly the floor wide and the empty slot beside other rows matches it.
            remove.CustomMinimumSize = new Vector2((float)ChromeMetrics.ButtonSide, (float)ChromeMetrics.ButtonSide);
            remove.SetTip(model.ObserveOnly ? "Remove this side" : "Remove this opponent");
            line.AddChild(remove);
        }
        else
        {
            line.AddChild(new Control { CustomMinimumSize = new Vector2((float)ChromeMetrics.ButtonSide, 0f) });
        }

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        box.AddChild(line);
        if (row.Kind == SeatKind.Ai)
        {
            box.AddChild(commanders.ButtonFor(model, index));
        }

        return box;
    }
}
