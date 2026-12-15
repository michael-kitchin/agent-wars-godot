using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Maps;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;

namespace AgentWars.Presentation.Lobby;

/// <summary>The choices of the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: Holds the map, the sides (two up to the map's maximum), each side's home with no repeats, and Observe only, and turns them into the seats of a local match. It holds no node, no clock and no random source: the randomize button passes a picker.</para>
/// <para>When to use: The screen keeps one and replaces it with the result of each change.</para>
/// <para>Expected outcome: An immutable model. Every change returns a model that still obeys the rules: two to the map's maximum sides, and no home twice.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record LobbyModel
{
    /// <summary>The fewest sides of a match.</summary>
    /// <remarks>
    /// <para>Purpose: A match needs two sides.</para>
    /// <para>When to use: By <see cref="RemoveSide"/>.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MinSides = 2;

    /// <summary>The sentence shown when no map is installed.</summary>
    /// <remarks>
    /// <para>Purpose: An exported client may carry no map at all.</para>
    /// <para>When to use: When the map list is empty.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoMapsText = "No map is installed.";

    /// <summary>The maps whose data is installed.</summary>
    /// <remarks>
    /// <para>Purpose: The map list.</para>
    /// <para>When to use: When drawing the map chooser.</para>
    /// <para>Expected outcome: The summaries that the screen was given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<MapSummary> Maps { get; init; }

    /// <summary>The chosen map, or null when none is installed.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the rows' maximum and the homes.</para>
    /// <para>When to use: When drawing the screen.</para>
    /// <para>Expected outcome: One of <see cref="Maps"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapSummary? Map { get; init; }

    /// <summary>The sides.</summary>
    /// <remarks>
    /// <para>Purpose: One row per side.</para>
    /// <para>When to use: When drawing the screen.</para>
    /// <para>Expected outcome: Two to the map's maximum rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<LobbyRow> Rows { get; init; } = [];

    /// <summary>Whether every side is AI and the player only watches.</summary>
    /// <remarks>
    /// <para>Purpose: Observe only.</para>
    /// <para>When to use: When drawing the checkbox and building the match.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ObserveOnly { get; init; }

    /// <summary>The choices of the Forces section and the Game Options popover.</summary>
    /// <remarks>
    /// <para>Purpose: The size, month, victory, bonuses, fog and nickname go with the match that Start makes.</para>
    /// <para>When to use: Read when drawing the sections and when starting.</para>
    /// <para>Expected outcome: The reference's defaults until the player chooses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyOptions Options { get; init; } = LobbyOptions.Default;

    /// <summary>The commander settings of each row, from the first row.</summary>
    /// <remarks>
    /// <para>Purpose: A row's model, effort, provider, doctrine and nickname. The human row's entry is never used. The key is not here, because the presentation never holds one.</para>
    /// <para>When to use: When a commander button or popover is drawn and when the match starts.</para>
    /// <para>Expected outcome: At most one entry for each row. A missing entry reads as <see cref="Starting"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<CommanderChoice> Commanders { get; init; } = [];

    /// <summary>The commander that a new row starts with.</summary>
    /// <remarks>
    /// <para>Purpose: The model picked last, as the reference keeps it app-wide, so a new game starts from it.</para>
    /// <para>When to use: When the rows are built again, and by <see cref="AddSide"/> for the first AI row.</para>
    /// <para>Expected outcome: No model until one was picked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderChoice Starting { get; init; } = CommanderChoice.None;

    /// <summary>The commanders of the last game.</summary>
    /// <remarks>
    /// <para>Purpose: What the first AI row's Copy from Last Game button copies.</para>
    /// <para>When to use: By the copy buttons.</para>
    /// <para>Expected outcome: Empty until a match was started on this computer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LastGameCommanders LastGame { get; init; } = LastGameCommanders.Empty;

    /// <summary>Gives a row's commander settings.</summary>
    /// <remarks>
    /// <para>Purpose: Reads <see cref="Commanders"/> without a bounds check at each caller.</para>
    /// <para>When to use: By the row, the popover and the start.</para>
    /// <para>Expected outcome: The row's entry, or <see cref="Starting"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    public CommanderChoice CommanderAt(int row) => row >= 0 && row < Commanders.Length ? Commanders[row] : Starting;

    /// <summary>Sets a row's commander settings.</summary>
    /// <remarks>
    /// <para>Purpose: The popover's change and the copy button.</para>
    /// <para>When to use: When the player changes a field of a commander.</para>
    /// <para>Expected outcome: The row holds the choice. Unchanged for a row that does not exist.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    /// <param name="choice">The new settings.</param>
    public LobbyModel WithCommander(int row, CommanderChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        if (row < 0 || row >= Rows.Length)
        {
            return this;
        }

        ImmutableArray<CommanderChoice> all = [.. Enumerable.Range(0, Rows.Length).Select(CommanderAt)];
        return this with { Commanders = all.SetItem(row, choice) };
    }

    /// <summary>Copies the commander of another row, or of the last game, onto a row.</summary>
    /// <remarks>
    /// <para>Purpose: The copy button of a commander popover.</para>
    /// <para>When to use: When the button is pressed.</para>
    /// <para>Expected outcome: The row holds the source's model, effort, provider and doctrine and keeps its own nickname. Unchanged when the row has no copy button or no previous game.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    public LobbyModel CopyCommander(int row)
    {
        ImmutableArray<SeatKind> kinds = [.. Rows.Select(candidate => candidate.Kind)];
        if (CommanderCopy.ButtonFor(kinds, ObserveOnly, row, LastGame.HasPreviousGame) is not { Disabled: false } button)
        {
            return this;
        }

        CommanderChoice? source = button.Source == CopySource.PreviousGame
            ? LastGame.Rows[0].Choice with { HasKey = RememberedKey }
            : CommanderCopy.PreviousAiRow(kinds, row) is { } above ? CommanderAt(above) : null;
        return source is null ? this : WithCommander(row, CommanderCopy.KeepingNickname(source, CommanderAt(row)));
    }

    /// <summary>Gives every row the starting commander.</summary>
    /// <remarks>
    /// <para>Purpose: A new map or the Observe box builds the rows again, and the reference then starts each from the app-wide model.</para>
    /// <para>When to use: After the rows were rebuilt.</para>
    /// <para>Expected outcome: One entry for each row, all equal to <see cref="Starting"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyModel WithFreshCommanders()
    {
        int firstAi = Enumerable.Range(0, Rows.Length).FirstOrDefault(index => Rows[index].Kind == SeatKind.Ai, -1);
        return this with { Commanders = [.. Rows.Select((_, index) => index == firstAi ? Starting with { HasKey = RememberedKey } : Starting)], Generation = Generation + 1 };
    }

    /// <summary>Whether the client holds a remembered key for the first AI row.</summary>
    /// <remarks>
    /// <para>Purpose: A new game fills only the first AI row's key from the one remembered. The key itself stays in the client.</para>
    /// <para>When to use: Set when the screen is made.</para>
    /// <para>Expected outcome: False until the client says otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool RememberedKey { get; init; }

    /// <summary>Counts how often the rows were built again.</summary>
    /// <remarks>
    /// <para>Purpose: The client keeps the keys apart, and a new count tells it to start them over.</para>
    /// <para>When to use: By the client when the model changes.</para>
    /// <para>Expected outcome: One higher each time a map, a region or the Observe box built the rows again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Generation { get; init; }

    /// <summary>Sets the commanders of the last game and the model to start from.</summary>
    /// <remarks>
    /// <para>Purpose: The client reads them from its settings when the screen opens.</para>
    /// <para>When to use: When the model is made.</para>
    /// <para>Expected outcome: The last game kept, the starting model taken from it, and every row fresh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="last">The commanders of the last game.</param>
    /// <param name="rememberedKey">Whether the client holds a remembered key.</param>
    public LobbyModel WithLastGame(LastGameCommanders last, bool rememberedKey)
    {
        ArgumentNullException.ThrowIfNull(last);
        return (this with { LastGame = last, RememberedKey = rememberedKey, Starting = CommanderChoice.None with { ModelId = last.LastModelId } }).WithFreshCommanders();
    }

    /// <summary>Gives the new last row the commander of the AI row above.</summary>
    /// <remarks>
    /// <para>Purpose: Add another opponent copies the previous AI row, and leaves the nickname to the home.</para>
    /// <para>When to use: By <see cref="AddSide"/>.</para>
    /// <para>Expected outcome: The last row's entry set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="grown">The model with the row added.</param>
    private LobbyModel AfterAddedSide(LobbyModel grown)
    {
        int added = grown.Rows.Length - 1;
        CommanderChoice? lastAi = grown.Rows.Take(added).Select((_, index) => index).Where(index => grown.Rows[index].Kind == SeatKind.Ai).Select(grown.CommanderAt).LastOrDefault();
        return grown.WithCommander(added, CommanderCopy.ForNewSide(lastAi, Starting));
    }

    /// <summary>Gives the model other options.</summary>
    /// <remarks>
    /// <para>Purpose: A choice in the Forces section or the popover.</para>
    /// <para>When to use: When a control changes.</para>
    /// <para>Expected outcome: The same rows and map with the new options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The new options.</param>
    /// <returns>The new model.</returns>
    public LobbyModel WithOptions(LobbyOptions options) => this with { Options = options };

    /// <summary>Whether Start can be pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Start needs a map and a home for every row.</para>
    /// <para>When to use: When drawing the Start button.</para>
    /// <para>Expected outcome: True when Start is enabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanStart => Map is not null && Rows.Length >= MinSides && Rows.All(row => row.HomeId is not null);

    /// <summary>Why Start cannot be pressed, or null when it can.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's <c>startBlockedReason</c>, which the disabled button's tip shows.</para>
    /// <para>When to use: When drawing Start.</para>
    /// <para>Expected outcome: "At least 2 sides", "Each side needs a home", "Two sides share a home", or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? StartBlockedReason =>
        Map is null || Rows.Length < MinSides ? "At least 2 sides"
        : Rows.Any(row => row.HomeId is null) ? "Each side needs a home"
        : Rows.Select(row => row.HomeId).Distinct(StringComparer.Ordinal).Count() != Rows.Length ? "Two sides share a home"
        : null;

    /// <summary>Why no side can be added, or null when one can.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's <c>addRowBlockedReason</c>, which the disabled button's tip shows. The limit is the map's own.</para>
    /// <para>When to use: When drawing Add another opponent.</para>
    /// <para>Expected outcome: "Up to N sides", or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? AddBlockedReason => Map is not null && Rows.Length >= Map.MaxSides ? string.Create(CultureInfo.InvariantCulture, $"Up to {Map.MaxSides} sides") : null;

    /// <summary>The sentence that says what Start will do.</summary>
    /// <remarks>
    /// <para>Purpose: One caption under the choices.</para>
    /// <para>When to use: When drawing the screen.</para>
    /// <para>Expected outcome: For example "Start the regional game when ready.", or the no-maps sentence. It reads the same while observing, as in the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Caption => Map is null
        ? NoMapsText
        : $"Start the {(string.Equals(Map.Id, MapCatalog.GlobalId, StringComparison.Ordinal) ? "global" : "regional")} game when ready.";

    /// <summary>The sentence that says what Start will do, for the screen's own place.</summary>
    /// <remarks>
    /// <para>Purpose: Over a running match the reference says "Start a new {global or regional} game when ready."</para>
    /// <para>When to use: When drawing the header of the screen.</para>
    /// <para>Expected outcome: <see cref="Caption"/> without a match, and the "new game" sentence over one. The no-maps sentence stays as it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="overMatch">Whether a match runs under the screen.</param>
    /// <returns>The sentence.</returns>
    public string CaptionFor(bool overMatch) => overMatch && Map is not null ? Caption.Replace("Start the ", "Start a new ", StringComparison.Ordinal) : Caption;

    /// <summary>The line that says how many sides there are.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's caption of the Sides section.</para>
    /// <para>When to use: When drawing the screen with a map.</para>
    /// <para>Expected outcome: For example "2 of 6 sides in play", or "2 of 6 sides, all AI" while observing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string SidesCaption =>
        string.Create(CultureInfo.InvariantCulture, $"{Rows.Length} of {Map?.MaxSides ?? 0} sides{(ObserveOnly ? ", all AI" : " in play")}");

    /// <summary>The words of the button that adds a side.</summary>
    /// <remarks>
    /// <para>Purpose: While observing nobody is an opponent, so the reference says "side".</para>
    /// <para>When to use: When drawing the button.</para>
    /// <para>Expected outcome: "Add another opponent" or "Add another side".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string AddSideText => ObserveOnly ? "Add another side" : "Add another opponent";

    /// <summary>Names a row.</summary>
    /// <remarks>
    /// <para>Purpose: The rows have the reference's names.</para>
    /// <para>When to use: When drawing a row.</para>
    /// <para>Expected outcome: "Side 1" and so on while observing, and otherwise "You" for the human and "Opponent 1" and so on for the rest.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null row.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    public string NameOf(LobbyRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return ObserveOnly
            ? string.Create(CultureInfo.InvariantCulture, $"Side {row.Number}")
            : row.Kind == SeatKind.Human ? "You" : string.Create(CultureInfo.InvariantCulture, $"Opponent {row.Number - 1}");
    }

    /// <summary>Makes the model of a new screen.</summary>
    /// <remarks>
    /// <para>Purpose: Starts on the first map, or the given one, with two sides and the first free homes.</para>
    /// <para>When to use: When the screen opens.</para>
    /// <para>Expected outcome: A model. With no maps it has no map and no rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The installed maps.</param>
    /// <param name="mapId">The map to start on, or null for the first.</param>
    public static LobbyModel Create(ImmutableArray<MapSummary> maps, string? mapId = null)
    {
        MapSummary? map = maps.FirstOrDefault(candidate => string.Equals(candidate.Id, mapId, StringComparison.Ordinal)) ?? (maps.IsEmpty ? null : maps[0]);
        return new LobbyModel { Maps = maps, Map = map }.WithRows(Enumerable.Range(1, MinSides).Select(number => (number, (string?)null)));
    }

    /// <summary>Chooses another map.</summary>
    /// <remarks>
    /// <para>Purpose: Choosing a map reloads the rows. A map with fewer sides drops the last rows, and choices that still fit are kept.</para>
    /// <para>When to use: When the map chooser changes.</para>
    /// <para>Expected outcome: A model on the new map. A home that the new map does not have, or that an earlier row already holds, is replaced by the first free one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map's ID.</param>
    public LobbyModel ChooseMap(string mapId)
    {
        MapSummary? map = Maps.FirstOrDefault(candidate => string.Equals(candidate.Id, mapId, StringComparison.Ordinal));
        return map is null ? this : (this with { Map = map }).WithRows(Rows.Take(map.MaxSides).Select(row => (row.Number, row.HomeId))).WithFreshCommanders();
    }

    /// <summary>Chooses a home for one row.</summary>
    /// <remarks>
    /// <para>Purpose: Two rows cannot share a home.</para>
    /// <para>When to use: When a home dropdown changes.</para>
    /// <para>Expected outcome: The model with the home set, or unchanged when another row holds it or the map lacks it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    /// <param name="homeId">The home's ID.</param>
    public LobbyModel SetHome(int row, string homeId) =>
        Map is null || row < 0 || row >= Rows.Length || !Map.Homes.Any(home => string.Equals(home.Id, homeId, StringComparison.Ordinal)) || FreeHomes(row).All(home => !string.Equals(home.Id, homeId, StringComparison.Ordinal))
            ? this
            : (this with { Rows = Rows.SetItem(row, Rows[row] with { HomeId = homeId }) }).WithCommander(row, CommanderAt(row) with { Nickname = string.Empty });

    /// <summary>Lists the homes that one row may choose.</summary>
    /// <remarks>
    /// <para>Purpose: The row's own home and every home that no other row holds.</para>
    /// <para>When to use: When filling a home dropdown.</para>
    /// <para>Expected outcome: Homes in the map's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    public ImmutableArray<HomeSummary> FreeHomes(int row)
    {
        if (Map is null)
        {
            return [];
        }

        HashSet<string?> taken = [.. Rows.Where((_, index) => index != row).Select(other => other.HomeId)];
        return [.. Map.Homes.Where(home => !taken.Contains(home.Id))];
    }

    /// <summary>Lists every home of the map for one row's dropdown.</summary>
    /// <remarks>
    /// <para>Purpose: The reference keeps a home that another row holds in the list, disabled and followed by that row's name.</para>
    /// <para>When to use: When filling a home dropdown.</para>
    /// <para>Expected outcome: Every home in the map's order. The row's own home and the free ones have no holder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    public ImmutableArray<HomeChoice> HomeChoices(int row)
    {
        if (Map is null)
        {
            return [];
        }

        return
        [
            .. Map.Homes.Select(home =>
            {
                int holder = Enumerable.Range(0, Rows.Length).FirstOrDefault(index => index != row && string.Equals(Rows[index].HomeId, home.Id, StringComparison.Ordinal), -1);
                return new HomeChoice(home, holder < 0 ? null : NameOf(Rows[holder]));
            }),
        ];
    }

    /// <summary>Picks one of the regions at random, including the one shown, and a new home for every side.</summary>
    /// <remarks>
    /// <para>Purpose: The region's randomize button. The picker is the caller's, because no match exists yet.</para>
    /// <para>When to use: When the randomize button beside the Region dropdown is pressed.</para>
    /// <para>Expected outcome: A regional map with every row on a home that no other row holds. Unchanged when no region is installed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pick">Gives a number from 0 up to but not including its argument.</param>
    public LobbyModel RandomRegion(Func<int, int> pick)
    {
        ArgumentNullException.ThrowIfNull(pick);
        ImmutableArray<MapSummary> regions = [.. Maps.Where(map => !string.Equals(map.Id, MapCatalog.GlobalId, StringComparison.Ordinal))];
        if (regions.IsEmpty)
        {
            return this;
        }

        LobbyModel model = ChooseMap(regions[Math.Clamp(pick(regions.Length), 0, regions.Length - 1)].Id);
        for (int row = 0; row < model.Rows.Length; row++)
        {
            model = model.Randomize(row, pick);
        }

        return model;
    }

    /// <summary>Picks a free home for one row at random.</summary>
    /// <remarks>
    /// <para>Purpose: The randomize button. The picker is the caller's, because no match exists yet, so it uses a cryptographic number and not the match's random sources.</para>
    /// <para>When to use: When a randomize button is pressed.</para>
    /// <para>Expected outcome: The model with a free home chosen, which may be the row's own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    /// <param name="pick">Gives a number from 0 up to but not including its argument.</param>
    public LobbyModel Randomize(int row, Func<int, int> pick)
    {
        ArgumentNullException.ThrowIfNull(pick);
        ImmutableArray<HomeSummary> free = FreeHomes(row);
        if (free.IsEmpty || row < 0 || row >= Rows.Length)
        {
            return this;
        }

        ImmutableArray<HomeSummary> withCities = [.. free.Where(home => !SeatResolution.CitylessHomeIds.Contains(home.Id))];
        ImmutableArray<HomeSummary> from = withCities.IsEmpty ? free : withCities;
        return SetHome(row, from[Math.Clamp(pick(from.Length), 0, from.Length - 1)].Id);
    }

    /// <summary>Adds a side.</summary>
    /// <remarks>
    /// <para>Purpose: The Add side control, up to the map's maximum.</para>
    /// <para>When to use: When the control is pressed.</para>
    /// <para>Expected outcome: One more row with the first free home, or no change at the maximum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyModel AddSide() =>
        Map is null || Rows.Length >= Map.MaxSides ? this : AfterAddedSide(WithRows([.. Rows.Select(row => (row.Number, row.HomeId)), (Rows.Length + 1, (string?)null)]));

    /// <summary>Removes the last side.</summary>
    /// <remarks>
    /// <para>Purpose: The Remove side control, down to two.</para>
    /// <para>When to use: When the control is pressed.</para>
    /// <para>Expected outcome: One fewer row, or no change at two.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyModel RemoveSide() => Rows.Length <= MinSides ? this : this with { Rows = Rows.RemoveAt(Rows.Length - 1), Commanders = [.. Commanders.Take(Rows.Length - 1)] };

    /// <summary>Ticks or unticks Observe only.</summary>
    /// <remarks>
    /// <para>Purpose: With it every seat is AI.</para>
    /// <para>When to use: When the checkbox changes.</para>
    /// <para>Expected outcome: The model with every row's kind set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="observeOnly">Whether to observe only.</param>
    public LobbyModel WithObserveOnly(bool observeOnly) =>
        (this with { ObserveOnly = observeOnly }).WithRows(Rows.Select(row => (row.Number, row.HomeId))).WithFreshCommanders();

    /// <summary>Gives the seats of the match to start.</summary>
    /// <remarks>
    /// <para>Purpose: The local match takes one seat request per row, the human first, or all AI when observing.</para>
    /// <para>When to use: When Start is pressed and <see cref="CanStart"/> is true.</para>
    /// <para>Expected outcome: One request per row in row order, each with its home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SeatRequest> ToSeatRequests() => [.. Rows.Select((row, index) => row.Kind == SeatKind.Human
        ? new SeatRequest(row.Kind, row.HomeId, Nickname: Options.SeatNickname())
        : new SeatRequest(row.Kind, row.HomeId, CommanderAt(index).Doctrine, Nicknames.ForAiSeat(CommanderAt(index).Nickname, HomeNameOf(row))))];

    /// <summary>Gives the display name of a row's home.</summary>
    /// <remarks>
    /// <para>Purpose: The nickname that only repeats the short home name is stored as none.</para>
    /// <para>When to use: By <see cref="ToSeatRequests"/> and the nickname field.</para>
    /// <para>Expected outcome: The name, or an empty text for a row with no home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    public string HomeNameOf(LobbyRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return Map?.Homes.FirstOrDefault(home => string.Equals(home.Id, row.HomeId, StringComparison.Ordinal))?.DisplayName ?? string.Empty;
    }

    /// <summary>Takes the first home that no row holds yet.</summary>
    /// <remarks>
    /// <para>Purpose: A row with no wish gets a home where its side survives the first turn, so the homes without urban cells come last.</para>
    /// <para>When to use: By <see cref="WithRows"/>.</para>
    /// <para>Expected outcome: The ID, now added to <paramref name="used"/>, or null when every home is taken.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="used">The homes that rows hold.</param>
    private string? FirstUnused(HashSet<string> used)
    {
        string? home = Map!.Homes.Select(candidate => candidate.Id).FirstOrDefault(id => !used.Contains(id) && !SeatResolution.CitylessHomeIds.Contains(id))
            ?? Map.Homes.Select(candidate => candidate.Id).FirstOrDefault(id => !used.Contains(id));
        if (home is not null)
        {
            used.Add(home);
        }

        return home;
    }

    /// <summary>Rebuilds the rows.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the homes that still fit and gives the first free home to a row that has none, so the rules always hold.</para>
    /// <para>When to use: After any change of the map, the number of rows or Observe only.</para>
    /// <para>Expected outcome: Rows numbered from 1 with a kind and a distinct home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wanted">The row numbers with the homes that they would like.</param>
    private LobbyModel WithRows(IEnumerable<(int Number, string? HomeId)> wanted)
    {
        if (Map is null)
        {
            return this with { Rows = [] };
        }

        HashSet<string> valid = [.. Map.Homes.Select(home => home.Id)];
        HashSet<string> used = [];
        List<(int Number, string? HomeId)> kept = [];
        foreach ((int number, string? homeId) in wanted)
        {
            bool fits = homeId is not null && valid.Contains(homeId) && used.Add(homeId);
            kept.Add((number, fits ? homeId : null));
        }

        ImmutableArray<LobbyRow>.Builder rows = ImmutableArray.CreateBuilder<LobbyRow>();
        foreach ((int number, string? homeId) in kept)
        {
            string? home = homeId ?? FirstUnused(used);
            rows.Add(new LobbyRow(number, number == 1 && !ObserveOnly ? SeatKind.Human : SeatKind.Ai, home));
        }

        return this with { Rows = rows.ToImmutable() };
    }
}
