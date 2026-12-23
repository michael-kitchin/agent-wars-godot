using AgentWars.Core.Maps;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot;

/// <summary>Adds the helpers that a launch option asks for.</summary>
/// <remarks>
/// <para>Purpose: Keeps the screenshot and the frame time measurement out of <see cref="MapView"/>. Each is a child node that waits for the map and quits the program when it is done.</para>
/// <para>When to use: Call <see cref="Attach"/> once when the map view starts.</para>
/// <para>Expected outcome: A screenshot node for <c>screenshot=</c> and a measurement node for <c>measure=</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MapLaunchActions
{
    /// <summary>Adds the nodes for the given options.</summary>
    /// <remarks>
    /// <para>Purpose: Both nodes wait until <see cref="MapView.IsLoaded"/>, and stop when <see cref="MapView.HasFailed"/>.</para>
    /// <para>When to use: Once, when the map view starts.</para>
    /// <para>Expected outcome: Zero, one or two child nodes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The map view.</param>
    /// <param name="options">The launch options.</param>
    public static void Attach(MapView view, MapLaunchOptions options)
    {
        if (options.Screenshot is string picture)
        {
            view.AddChild(new MapScreenshot { Path = picture, IsReady = () => view.IsLoaded, HasFailed = () => view.HasFailed });
        }

        if (options.Measure is string file)
        {
            MapBusyLoad? load = null;
            if (options.Busy is Uri address)
            {
                string[] starts = [ProjectSettings.GlobalizePath("res://"), System.IO.Path.GetDirectoryName(OS.GetExecutablePath()) ?? string.Empty];
                load = new MapBusyLoad(address, PackFolderLocator.Find(starts), options.MapId);
                load.Start();
            }

            view.AddChild(new MapMeasurement { View = view, Options = options, File = file, Load = load });
        }
    }
}
