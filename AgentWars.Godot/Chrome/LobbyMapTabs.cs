using AgentWars.Core.Maps;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;
using static AgentWars.Godot.Chrome.LobbyParts;

namespace AgentWars.Godot.Chrome;

/// <summary>Builds the Global and Regional tabs of the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: Keeps the screen's file short. The tabs choose the map, and the Regional tab adds the region choice.</para>
/// <para>When to use: By <see cref="LobbyScreen"/> each time it renders the Map section.</para>
/// <para>Expected outcome: Controls that call back with a changed model.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LobbyMapTabs
{
    /// <summary>Adds the Global and Regional tabs, and the region choice.</summary>
    /// <remarks>
    /// <para>Purpose: The reference chooses the global map or a region on two tabs. Global is the global map, and Regional lists every other map.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: The region to remember, and the tabs, with the chosen one in the on color and a line under it, and under Regional the Region dropdown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The Map section.</param>
    /// <param name="model">The model.</param>
    /// <param name="regionId">The region that was last chosen, which the Regional tab returns to.</param>
    /// <param name="use">What to do with a changed model.</param>
    internal static string? Add(VBoxContainer body, LobbyModel model, string? regionId, Action<LobbyModel> use)
    {
        bool global = string.Equals(model.Map!.Id, MapCatalog.GlobalId, StringComparison.Ordinal);
        MapSummary[] regions = [.. model.Maps.Where(map => !string.Equals(map.Id, MapCatalog.GlobalId, StringComparison.Ordinal))];
        if (!global)
        {
            regionId = model.Map.Id;
        }

        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", 0);
        MapSummary? globalMap = model.Maps.FirstOrDefault(map => string.Equals(map.Id, MapCatalog.GlobalId, StringComparison.Ordinal));
        Button globalTab = Tab("Global", global, globalMap is not null, () => use(model.ChooseMap(MapCatalog.GlobalId)));
        globalTab.SetTip(ControlTipKind.GlobalTab);
        tabs.AddChild(globalTab);
        string? target = regions.FirstOrDefault(map => string.Equals(map.Id, regionId, StringComparison.Ordinal))?.Id ?? regions.FirstOrDefault()?.Id;
        Button regionalTab = Tab("Regional", !global, target is not null, () => use(model.ChooseMap(target!)));
        regionalTab.SetTip(ControlTipKind.RegionalTab);
        tabs.AddChild(regionalTab);
        body.AddChild(tabs);
        body.AddChild(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Border) });
        body.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 12f) });
        if (global)
        {
            return regionId;
        }

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(new Label { Text = "Region", CustomMinimumSize = new Vector2(60f, 0f) });
        var picker = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        for (int index = 0; index < regions.Length; index++)
        {
            picker.AddItem(regions[index].DisplayName, index);
            if (string.Equals(regions[index].Id, model.Map.Id, StringComparison.Ordinal))
            {
                picker.Selected = index;
            }
        }

        picker.ItemSelected += index => use(model.ChooseMap(regions[(int)index].Id));
        picker.SetTip(ControlTipKind.RegionSelect);
        row.AddChild(picker);
        Button randomRegion = Action("\u21bb", true, () => use(model.RandomRegion(count => System.Security.Cryptography.RandomNumberGenerator.GetInt32(count))));
        randomRegion.CustomMinimumSize = new Vector2(30f, 30f);
        randomRegion.SetTip(ControlTipKind.RandomizeRegion);
        randomRegion.Name = "RandomRegion";
        row.AddChild(randomRegion);
        body.AddChild(row);

        return regionId;
    }
}
