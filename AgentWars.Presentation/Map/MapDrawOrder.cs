namespace AgentWars.Presentation.Map;

/// <summary>The render priorities of everything the map draws over its terrain.</summary>
/// <remarks>
/// <para>Purpose: One list that says what lies over what, from the ground lines up to the playback marks. Terrain and water come first, and the coastline and the hex marks have no number because the terrain's shader draws them in order. Lines come under the hex marks by a cover test in their shader, not by a priority, except that national borders lie over the territory border (<see cref="LiesOverTerritoryBorders"/>). The heat shimmer comes first, so it moves only the ground. The blur of a tilted view comes next, and then the street grid, under every line and over the blur, whose picture holds no see-through overlay and would paint the streets away. The cloud sheets lie over the ground lines and under everything that a player reads or acts on. The smoke over rubble rises through them. The fortification walls come right after the cloud sheets, so the cloud does not cover them. The gold selection ring lies on the ground with the hex marks, over the lines and under the airport, seaport and city marks, the names and the coins. Falling rain and snow lie over the pieces and under the order lines. Place names lie over lines and marks, and coins over names.</para>
/// <para>When to use: Whenever a material or a label needs a render priority.</para>
/// <para>Expected outcome: Constants that rise strictly in the order that <see cref="All"/> lists.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapDrawOrder
{
    /// <summary>The heat shimmer, first of all, so that it moves only the opaque ground and everything drawn after it stays crisp.</summary>
    public const int HeatShimmer = -30;

    /// <summary>The blur of a tilted view, under the street grid and every line, so that only the ground blurs. It draws the ground again from a picture without see-through overlays, so whatever it came after would vanish where it is full.</summary>
    public const int MiniatureBlur = -29;

    /// <summary>The street grid and paved tint of the cities, over the blur, which would paint them away, and under every line, so that each border draws over the streets.</summary>
    public const int StreetGrid = -28;

    /// <summary>State borders.</summary>
    public const int StateBorders = -26;

    /// <summary>Disputed state borders.</summary>
    public const int DisputedStateBorders = -25;

    /// <summary>National borders.</summary>
    public const int NationalBorders = -24;

    /// <summary>Disputed national borders.</summary>
    public const int DisputedNationalBorders = -23;

    /// <summary>Roads.</summary>
    public const int Roads = -22;

    /// <summary>Railways.</summary>
    public const int Railways = -21;

    /// <summary>The front lines where opposing units stand side by side, over roads and railways and under the city lights and clouds.</summary>
    public const int FrontLines = -20;

    /// <summary>The clearance lights on the tallest city blocks, over the ground lines and under the cloud sheets.</summary>
    public const int CityLights = -19;

    /// <summary>The lower cloud sheet, over the ground lines, which the cloud hazes with the ground.</summary>
    public const int LowerCloudSheet = -18;

    /// <summary>The upper cloud sheet.</summary>
    public const int UpperCloudSheet = -17;

    /// <summary>The smoke over rubble, over the clouds that it rises into and under the walls, marks, names and pieces.</summary>
    public const int Smoke = -16;

    /// <summary>The fortification walls, solid models that draw as if the cloud were not there, under the disks, the names and the coins.</summary>
    public const int FortificationWalls = -15;

    /// <summary>The black rims of the city and rubble disks, under their fill, so that a disk shows its own color.</summary>
    public const int InfraDiskRims = -14;

    /// <summary>The fill of the city and rubble disks, over the cloud and under the selection ring.</summary>
    public const int InfraDisks = -13;

    /// <summary>The gold selection ring on the ground under a selected stack.</summary>
    /// <remarks>
    /// <para>Purpose: The ring is drawn without a depth test so that hills do not hide it, which leaves its priority alone to decide what it covers. Below the piece bodies, the pieces cover it, and above the railways, it covers every line, as the hex marks of the terrain do.</para>
    /// <para>When to use: The material of the ring.</para>
    /// <para>Expected outcome: The ring shows around a piece and never across it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int SelectionRings = -12;

    /// <summary>The glyphs of the airport and seaport marks.</summary>
    public const int InfraMarks = -11;

    /// <summary>The halos of place and city names.</summary>
    public const int NameHalos = -10;

    /// <summary>Place and city names.</summary>
    public const int Names = -9;

    /// <summary>The halos of the labels of the inspection layers.</summary>
    public const int InspectionHalos = -8;

    /// <summary>The labels of the inspection layers.</summary>
    public const int InspectionLabels = -7;

    /// <summary>The bodies, tabs and stalks of the pieces, and the boards and posts of the build panels.</summary>
    public const int PieceBodies = 1;

    /// <summary>The type symbols and rings of the pieces, and the signs and text of the build panels.</summary>
    public const int PieceSymbols = 2;

    /// <summary>The halos of the counts and credit signs on the tabs of pieces.</summary>
    public const int PieceBadgeHalos = 3;

    /// <summary>The counts and credit signs on the tabs of pieces.</summary>
    public const int PieceBadges = 4;

    /// <summary>Falling rain and snow, which test depth against the pieces and panels and fall past and in front of them.</summary>
    public const int WeatherParticles = 5;

    /// <summary>Order lines.</summary>
    public const int OrderLines = 6;

    /// <summary>The colored sight line.</summary>
    public const int SightLines = 7;

    /// <summary>The soft glow behind a playback's marks, just under them.</summary>
    public const int PlaybackGlow = 8;

    /// <summary>The sprites and rings of a playback.</summary>
    public const int Playback = 9;

    /// <summary>Gives the priority of a kind of ground line.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the line layer set each kind's material to the number of this table, so that no layer holds a second copy of it.</para>
    /// <para>When to use: When a line material is made.</para>
    /// <para>Expected outcome: The constant of the kind, from <see cref="StateBorders"/> to <see cref="Railways"/>.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for the coastline, which the terrain's shader draws itself and which has no number.</para>
    /// </remarks>
    /// <param name="kind">The kind of line.</param>
    public static int Of(GroundLineKind kind) => kind switch
    {
        GroundLineKind.StateBorder => StateBorders,
        GroundLineKind.DisputedStateBorder => DisputedStateBorders,
        GroundLineKind.NationalBorder => NationalBorders,
        GroundLineKind.DisputedNationalBorder => DisputedNationalBorders,
        GroundLineKind.Road => Roads,
        GroundLineKind.Railway => Railways,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The coastline has no draw order number."),
    };

    /// <summary>Gives the priority of one of a city or rubble mark's two disks.</summary>
    /// <remarks>
    /// <para>Purpose: The rim is a larger disk under the fill. Drawn after it, its black would cover the fill and darken its color.</para>
    /// <para>When to use: When a disk material is made.</para>
    /// <para>Expected outcome: <see cref="InfraDiskRims"/> for the rim, <see cref="InfraDisks"/> for the fill.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rim">Whether this is the rim.</param>
    public static int OfDisk(bool rim) => rim ? InfraDiskRims : InfraDisks;

    /// <summary>Tells whether a kind of ground line lies over the territory border.</summary>
    /// <remarks>
    /// <para>Purpose: The user's choice: where a national border meets a side's territory border, the national border stays over it, while the hex edge, the home dashes and the selection ring stay over the national border. Every other line lies under all the hex marks.</para>
    /// <para>When to use: When a line material is made, to pick its cover test.</para>
    /// <para>Expected outcome: True for national and disputed national borders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind of line.</param>
    public static bool LiesOverTerritoryBorders(GroundLineKind kind) =>
        kind is GroundLineKind.NationalBorder or GroundLineKind.DisputedNationalBorder;

    /// <summary>Tells whether a kind of ground line lies beneath the city blocks and rubble.</summary>
    /// <remarks>
    /// <para>Purpose: The user's choice: roads and railways never cross the foot of a block, as the streets do not. Borders say where a side's land ends, so they stay over the blocks.</para>
    /// <para>When to use: When a line material is made, to pick its shader.</para>
    /// <para>Expected outcome: True for roads and railways.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind of line.</param>
    public static bool LiesUnderBlocks(GroundLineKind kind) => kind is GroundLineKind.Road or GroundLineKind.Railway;

    /// <summary>Gives every priority from the lowest to the highest.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check that the order rises strictly.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: The constants above, in drawing order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<int> All { get; } =
    [
        HeatShimmer,
        MiniatureBlur,
        StreetGrid,
        StateBorders,
        DisputedStateBorders,
        NationalBorders,
        DisputedNationalBorders,
        Roads,
        Railways,
        FrontLines,
        CityLights,
        LowerCloudSheet,
        UpperCloudSheet,
        Smoke,
        FortificationWalls,
        InfraDiskRims,
        InfraDisks,
        SelectionRings,
        InfraMarks,
        NameHalos,
        Names,
        InspectionHalos,
        InspectionLabels,
        PieceBodies,
        PieceSymbols,
        PieceBadgeHalos,
        PieceBadges,
        WeatherParticles,
        OrderLines,
        SightLines,
        PlaybackGlow,
        Playback,
    ];
}
