using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Recordings;

/// <summary>Turns a recorded result into the playback of the turn that it resolved.</summary>
/// <remarks>
/// <para>Purpose: Fills the same <see cref="TurnPlayback"/> that the host sends for a live turn, plus the sight lines and the hexes lost without a fight. It reads only the members that <see cref="ResolutionJson"/> declares, never the commanders' strategy or any text.</para>
/// <para>When to use: By the recording, for each step after the first.</para>
/// <para>Expected outcome: The playback of the newest result that can be read, or null when none can.</para>
/// <para>Exceptions: None. A result that cannot be read is skipped with one log line.</para>
/// </remarks>
internal static class ResolutionPlaybacks
{
    /// <summary>Reads the newest readable strategic result of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Electron skips a result that it cannot read and takes the newest one that it can. A result of kind tactical is ignored.</para>
    /// <para>When to use: By <see cref="MatchRecording.ReadTurn"/>.</para>
    /// <para>Expected outcome: The bundle, or null with one log line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="results">The packed results recorded after the turn before, in file order.</param>
    /// <param name="before">The snapshot that the animation starts from.</param>
    /// <param name="after">The snapshot that the animation ends on.</param>
    /// <param name="map">The loaded map.</param>
    public static PlaybackBundle? Read(ImmutableArray<PackedRow> results, BuiltSnapshot before, BuiltSnapshot after, GameMap map)
    {
        for (int index = results.Length - 1; index >= 0; index--)
        {
            try
            {
                ResolutionRowJson row = RecordingRows.Unpack<ResolutionRowJson>(results[index]);
                if (string.Equals(row.Kind, "strategic", StringComparison.Ordinal) && row.Result is { } result)
                {
                    return new ResultReader(result, before, after, map).Build();
                }
            }
            catch (RecordingException exception)
            {
                GameLog.Info("A recorded result cannot be read: {0}", exception.Problem);
            }
        }

        GameLog.Info("No readable result was found for the turn {0}", before.View.TurnNumber);
        return null;
    }

    /// <summary>Reads one result against the snapshots on both sides of it.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the lookups that every list of the result needs.</para>
    /// <para>When to use: By <see cref="Read"/>, once for each result.</para>
    /// <para>Expected outcome: <see cref="Build"/> returns the bundle.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> for a text or hex that cannot be read.</para>
    /// </remarks>
    /// <param name="result">The result.</param>
    /// <param name="before">The snapshot before.</param>
    /// <param name="after">The snapshot after.</param>
    /// <param name="map">The loaded map.</param>
    private sealed class ResultReader(ResolutionJson result, BuiltSnapshot before, BuiltSnapshot after, GameMap map)
    {
        /// <summary>The owner of each unit that a snapshot holds, the later snapshot first.</summary>
        /// <remarks>
        /// <para>Purpose: A move without an owner takes it from the unit.</para>
        /// <para>When to use: By <see cref="OwnerOf"/>.</para>
        /// <para>Expected outcome: Built once, on first use.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly Lazy<Dictionary<UnitId, Owner>> _owners = new(() =>
        {
            var owners = new Dictionary<UnitId, Owner>();
            foreach (SeenUnit unit in after.View.OtherUnits.Concat(before.View.OtherUnits))
            {
                owners.TryAdd(unit.Id, unit.Owner);
            }

            return owners;
        });

        /// <summary>Builds the playback.</summary>
        /// <remarks>
        /// <para>Purpose: Reads launches, flights, shots, losses, moves and dice in the order of the table of the plan.</para>
        /// <para>When to use: Once.</para>
        /// <para>Expected outcome: The bundle.</para>
        /// </remarks>
        /// <exception cref="RecordingException">A text or a hex cannot be read, or a list is too long.</exception>
        public PlaybackBundle Build()
        {
            RecordingNames names = after.Names;
            ImmutableArray<PlaybackLaunch> launches = [.. RecordingNames.Guard(result.MissileLaunches).Select(launch =>
                new PlaybackLaunch(names.Owner(launch.Player), launch.FromH3Index is null ? null : OnMap(launch.FromH3Index), OnMap(launch.TargetH3Index)))];
            HashSet<UnitId> launched = [.. RecordingNames.Guard(result.MissileLaunches).Select(launch => RecordingNames.Unit(launch.UnitId))];
            ImmutableArray<PlaybackLoss> losses = Losses(launched);
            var playback = new TurnPlayback(before.View.TurnNumber)
            {
                Launches = launches,
                Flights = Flights(),
                Shots = Shots(),
                Moves = Moves(losses),
                Losses = losses,
                AirDice = Dice(result.AirStrikeDiceRolls),
                RangedDice = Dice(result.RangedDiceRolls),
                MeleeDice = Dice(result.MeleeDiceRolls),
            };
            ImmutableArray<SightBeam> sights = [.. RecordingNames.Guard(result.SightCues).Select(cue =>
                new SightBeam(names.Seat(cue.SeatId), OnMap(cue.FromH3Index), OnMap(cue.ToH3Index), cue.IsNewContact == true))];
            ImmutableArray<HexCell> lost = [.. RecordingNames.Guard(result.ControlLossLightningHexes).Select(OnMap)];
            return new PlaybackBundle(playback, sights, lost);
        }

        /// <summary>Reads a hex and checks that the map has it.</summary>
        /// <remarks>
        /// <para>Purpose: A hex that the map lacks makes the result unreadable.</para>
        /// <para>When to use: For every hex text of the result.</para>
        /// <para>Expected outcome: The cell.</para>
        /// </remarks>
        /// <exception cref="RecordingException">The text is no hex, or the map lacks it.</exception>
        /// <param name="text">The H3 text.</param>
        private HexCell OnMap(string? text)
        {
            HexCell cell = RecordingNames.Cell(text);
            return map.Hexes.ContainsKey(cell) ? cell : throw RecordingNames.Damaged();
        }

        /// <summary>Finds the owner of a unit in either snapshot.</summary>
        /// <remarks>
        /// <para>Purpose: Gives a move without an owner its owner, from the unit in the snapshot after the turn, then the one before it, and last the seat the Electron game calls <c>human</c>.</para>
        /// <para>When to use: For a move with no <c>player</c>, and for cargo that moves with its carrier.</para>
        /// <para>Expected outcome: The owner, or null when nothing names the unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="unit">The unit.</param>
        private Owner? OwnerOf(UnitId unit) => _owners.Value.TryGetValue(unit, out Owner owner) ? owner : after.Names.HumanOwner();

        /// <summary>Reads the flights of the air stage.</summary>
        /// <remarks>
        /// <para>Purpose: Air strikes first, then drops, whose infantry is landed. The cargo of an air unit is read from the snapshot before.</para>
        /// <para>When to use: By <see cref="Build"/>.</para>
        /// <para>Expected outcome: One flight for each row.</para>
        /// </remarks>
        /// <exception cref="RecordingException">A text cannot be read.</exception>
        private ImmutableArray<PlaybackFlight> Flights()
        {
            RecordingNames names = after.Names;
            var flights = ImmutableArray.CreateBuilder<PlaybackFlight>();
            foreach (AirMoveJson move in RecordingNames.Guard(result.AirStrikeMoves))
            {
                UnitId unit = RecordingNames.Unit(move.UnitId);
                flights.Add(new PlaybackFlight(unit, names.Owner(move.Player), OnMap(move.FromH3Index), OnMap(move.TargetH3Index), move.ReturnsToBase == true, [])
                {
                    Aboard = Aboard(unit),
                });
            }

            foreach (AirDropJson move in RecordingNames.Guard(result.AirDropMoves))
            {
                UnitId unit = RecordingNames.Unit(move.UnitId);
                flights.Add(new PlaybackFlight(
                    unit, names.Owner(move.Player), OnMap(move.FromH3Index), OnMap(move.TargetH3Index), move.ReturnsToBase == true,
                    [.. RecordingNames.Guard(move.InfantryUnitIds).Select(RecordingNames.Unit)])
                {
                    Aboard = Aboard(unit),
                });
            }

            return flights.ToImmutable();
        }

        /// <summary>Lists the units that an air unit carried at the start of the turn.</summary>
        /// <remarks>
        /// <para>Purpose: The flight needs its cargo.</para>
        /// <para>When to use: By <see cref="Flights"/>.</para>
        /// <para>Expected outcome: The units whose carrier in the snapshot before is the air unit, in ID order.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="carrier">The air unit.</param>
        private ImmutableArray<UnitId> Aboard(UnitId carrier) =>
            [.. before.Carriers.Where(pair => pair.Value == carrier).Select(pair => pair.Key).Order()];

        /// <summary>Reads the lines of ranged fire.</summary>
        /// <remarks>
        /// <para>Purpose: The file does not name the shooter's owner, so it is null, and a line of style airStrike is from the air. Equal lines are merged, as for a live turn.</para>
        /// <para>When to use: By <see cref="Build"/>.</para>
        /// <para>Expected outcome: One shot for each distinct pair of hexes.</para>
        /// </remarks>
        /// <exception cref="RecordingException">A hex cannot be read.</exception>
        private ImmutableArray<PlaybackShot> Shots()
        {
            List<PlaybackShot> merged = [];
            foreach (ShotJson line in RecordingNames.Guard(result.RangedResolutionShotLines))
            {
                var shot = new PlaybackShot(null, OnMap(line.FromH3Index), OnMap(line.ToH3Index), string.Equals(line.LineStyle, "airStrike", StringComparison.Ordinal));
                int found = merged.FindIndex(candidate => candidate.From == shot.From && candidate.To == shot.To);
                if (found < 0)
                {
                    merged.Add(shot);
                }
                else
                {
                    merged[found] = merged[found] with { FromAir = merged[found].FromAir && shot.FromAir };
                }
            }

            return [.. merged];
        }

        /// <summary>Reads the losses with their stages.</summary>
        /// <remarks>
        /// <para>Purpose: The four lists give their own stages. A unit that only the list of all removed units names is cargo that went down with its carrier and takes the stage of the carrier's loss, from the carrier table of the turn before, or else any other unit, such as an air unit that lost its base, is lost with the melee stage. A launched missile is no loss.</para>
        /// <para>When to use: By <see cref="Build"/>.</para>
        /// <para>Expected outcome: One loss for each lost unit, in the order of the stages.</para>
        /// </remarks>
        /// <exception cref="RecordingException">A text or a hex cannot be read.</exception>
        /// <param name="launched">The missiles that were launched, which are never lost units.</param>
        private ImmutableArray<PlaybackLoss> Losses(HashSet<UnitId> launched)
        {
            var losses = new List<PlaybackLoss>();
            var known = new Dictionary<UnitId, PlaybackStage>();
            void Add(PlaybackStage stage, RemovedUnitJson row)
            {
                UnitId unit = RecordingNames.Unit(row.Id);
                if (known.TryAdd(unit, stage))
                {
                    losses.Add(new PlaybackLoss(stage, unit, after.Names.Owner(row.Player), OnMap(row.H3Index)));
                }
            }

            foreach (RemovedUnitJson row in RecordingNames.Guard(result.MissileStrikeRemovedUnits))
            {
                Add(PlaybackStage.Missiles, row);
            }

            foreach (RemovedUnitJson row in RecordingNames.Guard(result.AirStrikeRemovedUnits))
            {
                Add(PlaybackStage.Air, row);
            }

            foreach (RemovedUnitJson row in RecordingNames.Guard(result.RangedRemovedUnits))
            {
                Add(PlaybackStage.Ranged, row);
            }

            foreach (RemovedUnitJson row in RecordingNames.Guard(result.MeleeRemovedUnits))
            {
                Add(PlaybackStage.Melee, row);
            }

            List<RemovedUnitJson> rest = [.. RecordingNames.Guard(result.RemovedUnits).Where(row => !known.ContainsKey(RecordingNames.Unit(row.Id)) && !launched.Contains(RecordingNames.Unit(row.Id)))];
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (RemovedUnitJson row in rest.ToList())
                {
                    if (before.Carriers.TryGetValue(RecordingNames.Unit(row.Id), out UnitId carrier) && known.TryGetValue(carrier, out PlaybackStage stage))
                    {
                        Add(stage, row);
                        rest.Remove(row);
                        changed = true;
                    }
                }
            }

            foreach (RemovedUnitJson row in rest)
            {
                Add(PlaybackStage.Melee, row);
            }

            return [.. losses];
        }

        /// <summary>Reads the marches, with cargo that travels inside its carrier.</summary>
        /// <remarks>
        /// <para>Purpose: Reads the moves of the human seats and then the AI seats. A move without an owner takes it from the unit. A unit gets its carrier from the snapshot after the turn when that carrier also moves, and a unit that is gone after the turn gets the carrier of before only when both moves have the same start and end. Cargo that is aboard before and after and has no move of its own gets one from its carrier. A move that the unit did not live to make is left out.</para>
        /// <para>When to use: By <see cref="Build"/>.</para>
        /// <para>Expected outcome: One move for each unit that glides.</para>
        /// </remarks>
        /// <exception cref="RecordingException">A text or a hex cannot be read.</exception>
        /// <param name="losses">The losses of the turn.</param>
        private ImmutableArray<PlaybackMove> Moves(ImmutableArray<PlaybackLoss> losses)
        {
            var raw = new Dictionary<UnitId, PlaybackMove>();
            foreach (MoveJson row in RecordingNames.Guard(result.HumanMoves).Concat(RecordingNames.Guard(result.AiMoves)))
            {
                UnitId unit = RecordingNames.Unit(row.UnitId);
                Owner? owner = string.IsNullOrEmpty(row.Player) ? OwnerOf(unit) : after.Names.Owner(row.Player);
                if (owner is null)
                {
                    continue;
                }

                ImmutableArray<HexCell> path = [.. RecordingNames.Guard(row.PathH3Indexes).Select(OnMap)];
                raw.TryAdd(unit, new PlaybackMove(unit, owner.Value, OnMap(row.FromH3Index), OnMap(row.ToH3Index), path));
            }

            var moves = new List<PlaybackMove>();
            foreach (PlaybackMove move in raw.Values)
            {
                moves.Add(move with { Carrier = CarrierOf(move, raw) });
            }

            foreach (PlaybackMove carrier in raw.Values.ToList())
            {
                foreach (UnitId cargo in before.Carriers.Where(pair => pair.Value == carrier.Unit && after.Carriers.GetValueOrDefault(pair.Key) == carrier.Unit && !raw.ContainsKey(pair.Key)).Select(pair => pair.Key).Order())
                {
                    if (OwnerOf(cargo) is { } owner)
                    {
                        moves.Add(new PlaybackMove(cargo, owner, carrier.From, carrier.To, carrier.Path) { Carrier = carrier.Unit });
                    }
                }
            }

            return [.. moves.Where(move => Plays(move, losses))];
        }

        /// <summary>Gives the carrier's ID for a move.</summary>
        /// <remarks>
        /// <para>Purpose: Implements the rule of <see cref="Moves"/>.</para>
        /// <para>When to use: By <see cref="Moves"/>.</para>
        /// <para>Expected outcome: The carrier unit, or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="move">The unit's move.</param>
        /// <param name="all">Every move of the turn by unit.</param>
        private UnitId? CarrierOf(PlaybackMove move, Dictionary<UnitId, PlaybackMove> all)
        {
            bool inAfter = after.View.OtherUnits.Any(unit => unit.Id == move.Unit);
            if (inAfter)
            {
                return after.Carriers.TryGetValue(move.Unit, out UnitId carrier) && all.ContainsKey(carrier) ? carrier : null;
            }

            return before.Carriers.TryGetValue(move.Unit, out UnitId old) && all.TryGetValue(old, out PlaybackMove? other) && other.From == move.From && other.To == move.To ? old : null;
        }

        /// <summary>Tells whether a unit lived to make its move.</summary>
        /// <remarks>
        /// <para>Purpose: Copies <c>marchPlayedForUnit</c>: a unit lost with the missile, air or ranged stage never walks, and one lost in melee walks only to the hex where it died.</para>
        /// <para>When to use: By <see cref="Moves"/>.</para>
        /// <para>Expected outcome: True for a survivor and for a melee death on the destination that is not the start.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="move">The move.</param>
        /// <param name="losses">The losses of the turn.</param>
        private static bool Plays(PlaybackMove move, ImmutableArray<PlaybackLoss> losses)
        {
            PlaybackLoss? loss = losses.FirstOrDefault(row => row.Unit == move.Unit);
            return loss is null || (loss.Stage == PlaybackStage.Melee && loss.Cell == move.To && loss.Cell != move.From);
        }

        /// <summary>Reads the dice of one stage.</summary>
        /// <remarks>
        /// <para>Purpose: Maps the Electron game's kinds to the port's, with an owner of null for the fire of an infrastructure, and <c>infrastructureCounterFire</c> as counter fire, <c>meleeAttack</c> as melee and the infrastructure type as the defense.</para>
        /// <para>When to use: By <see cref="Build"/>, for each of the three dice lists.</para>
        /// <para>Expected outcome: One die for each row.</para>
        /// </remarks>
        /// <exception cref="RecordingException">A kind or a text cannot be read.</exception>
        /// <param name="rows">The rows of the list.</param>
        private ImmutableArray<DieRoll> Dice(List<DieJson>? rows) =>
            [.. RecordingNames.Guard(rows).Select(row => new DieRoll
            {
                Kind = DieKind(row.Kind),
                Owner = row.Player is null ? null : after.Names.Owner(row.Player),
                Unit = row.UnitType is null ? null : UnitTypeOrNull(row.UnitType),
                Defense = row.InfrastructureType switch
                {
                    "urban" => StrikeTarget.Urban,
                    "airport" => StrikeTarget.Airport,
                    "seaport" => StrikeTarget.Seaport,
                    _ => null,
                },
                Threshold = row.Threshold ?? throw RecordingNames.Damaged(),
                Face = row.Face ?? throw RecordingNames.Damaged(),
                Cell = OnMap(row.AnchorH3Index),
            })];

        /// <summary>Maps the Electron game's die kind.</summary>
        /// <remarks>
        /// <para>Purpose: The seven texts of the file.</para>
        /// <para>When to use: By <see cref="Dice"/>.</para>
        /// <para>Expected outcome: The port's kind.</para>
        /// </remarks>
        /// <exception cref="RecordingException">The text is none of the seven.</exception>
        /// <param name="text">The kind text.</param>
        private static DieRollKind DieKind(string? text) => text switch
        {
            "airStrike" => DieRollKind.AirStrike,
            "antiAir" => DieRollKind.AntiAir,
            "infrastructureCounterFire" => DieRollKind.CounterFire,
            "ranged" => DieRollKind.Ranged,
            "returnFire" => DieRollKind.ReturnFire,
            "meleeAttack" => DieRollKind.Melee,
            "meleeDefense" => DieRollKind.MeleeDefense,
            _ => throw RecordingNames.Damaged(),
        };

        /// <summary>Reads a unit type, or null for a text that no type has.</summary>
        /// <remarks>
        /// <para>Purpose: A die only shows its unit's icon, so an unknown type shows none.</para>
        /// <para>When to use: By <see cref="Dice"/>.</para>
        /// <para>Expected outcome: The type, or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="text">The type text.</param>
        private static UnitType? UnitTypeOrNull(string text)
        {
            try
            {
                return StoredText.ParseUnitType(text);
            }
            catch (MatchStorageException)
            {
                return null;
            }
        }
    }
}
