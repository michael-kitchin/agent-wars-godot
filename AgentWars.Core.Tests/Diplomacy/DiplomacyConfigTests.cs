using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Tables;
using AgentWars.Core.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks that the match options for messages and agreements are written to and read from the match file.</summary>
/// <remarks>
/// <para>Purpose: Checks that the match options for messages and agreements are written to and read from the match file.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cases of <c>sideAgreementOptionsConfig.test.ts</c> and the new options.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DiplomacyConfigTests
{
    /// <summary>A fresh match reads default for every kind, and stored choices are read back.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first two cases of <c>sideAgreementOptionsConfig.test.ts</c> through the match file.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The default options round-trip, and a mixed choice round-trips.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AFreshMatchReadsDefaultForEveryKindAndStoredChoicesAreReadBack()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState fresh = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        Assert.Equal(AgreementOptions.Default, StoredStates.RoundTrip(map, fresh).Settings.Diplomacy.Agreements);

        AgreementOptions mixed = AgreementOptions.Default with { NonAggression = AgreementAllowance.Exclusive, JointAction = AgreementAllowance.Off };
        MatchState changed = DiplomacyMatches.With(fresh, new DiplomacySettings { Agreements = mixed });
        Assert.Equal(mixed, StoredStates.RoundTrip(map, changed).Settings.Diplomacy.Agreements);
    }

    /// <summary>Each option at a value other than its default is kept by the match file.</summary>
    /// <remarks>
    /// <para>Purpose: New: a file with every option changed keeps all of them.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: AI messages off, a mixed allowance, and both fixed options on.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EachOptionAtAValueOtherThanItsDefaultSurvivesTheFile()
    {
        GameMap map = StoredStates.Map("western_europe");
        var settings = new DiplomacySettings
        {
            AiMessages = false,
            Agreements = new AgreementOptions(AgreementAllowance.Off, AgreementAllowance.Exclusive, AgreementAllowance.Limited, AgreementAllowance.Unlimited, AgreementAllowance.Off),
            KnockedOutMayMessage = true,
            RevealDirectMessages = true,
        };

        MatchState read = StoredStates.RoundTrip(map, DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai), settings));

        Assert.Equal(settings, read.Settings.Diplomacy);
    }

    /// <summary>A damaged row reads as unlimited, and missing rows read as the reference reads them.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case, and checks the keys of the group.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Damaged options read as unlimited, a missing AI messages key reads as on, and a missing new key reads as off.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ADamagedOrMissingRowReadsAsTheReferenceReadsIt()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        var group = new DiplomacyConfig();
        Dictionary<string, string> values = group.Write(map, DiplomacyMatches.With(state, new DiplomacySettings { KnockedOutMayMessage = true })).ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        Assert.Equal(["ai_messages", "side_agreement_options", "knocked_out_messages", "reveal_direct_messages"], values.Keys);

        values["side_agreement_options"] = "not json";
        Assert.Equal(AgreementOptionsText.UnlimitedOptions, group.Read(values, map, state).Settings.Diplomacy.Agreements);

        MatchState bare = group.Read(new Dictionary<string, string>(StringComparer.Ordinal), map, state);
        Assert.Equal(new DiplomacySettings { Agreements = AgreementOptionsText.UnlimitedOptions }, bare.Settings.Diplomacy);
    }

    /// <summary>A file of version 3 is refused.</summary>
    /// <remarks>
    /// <para>Purpose: New: the format moved to 4 because this milestone adds tables and keys, and the reader refuses older files.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Reading a file whose version is 3 throws, and the message names both versions.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AFileOfVersionThreeIsRefused()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        using var folder = new TemporaryFolder();
        string path;
        using (MatchFile file = MatchFile.Create(folder.Path, TimeProvider.System))
        {
            path = file.FilePath;
            MatchTables.Initialize(file, map);
            MatchTables.Replace(file, map, state);
        }

        using (var connection = new SqliteConnection($"Data Source={path};Pooling=False"))
        {
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "PRAGMA user_version=4";
            command.ExecuteNonQuery();
        }

        MatchStorageException refused = Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(path, map));
        Assert.Contains("format version 4", refused.Message, StringComparison.Ordinal);
        Assert.Contains("version 12", refused.Message, StringComparison.Ordinal);
        Assert.Equal(12, MatchFileSettings.FormatVersion);
    }

}
