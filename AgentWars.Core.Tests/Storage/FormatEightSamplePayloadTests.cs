using System.Text.Json;
using System.Text.RegularExpressions;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests that the committed format 8 sample holds only invented text.</summary>
/// <remarks>
/// <para>Purpose: The compressed records of the sample show as hexadecimal, so a reviewer cannot read them. The test unpacks each one and finds every string in the plain rows of the script.</para>
/// <para>When to use: Run it after the sample is made again.</para>
/// <para>Expected outcome: The test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FormatEightSamplePayloadTests
{
    /// <summary>The text of the one event record, which the readable rows do not repeat.</summary>
    private const string InventedNote = "An invented note.";

    /// <summary>Every string of every unpacked record is a word that the sample's plain rows hold.</summary>
    [Fact]
    public void EveryStringInTheRecordsIsInThePlainRowsOfTheScript()
    {
        string plain = Regex.Replace(FormatEightSample.Script(), "X'[0-9A-F]*'", "''");
        using var folder = new TemporaryFolder();
        string path = FormatEightSample.Create(folder.Path);
        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadOnly));
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT payload, record_version FROM match_records";
        using SqliteDataReader reader = command.ExecuteReader();
        List<string> strangers = [];
        int records = 0;
        while (reader.Read())
        {
            records++;
            using JsonDocument document = RecordPayload.Document((byte[])reader.GetValue(0), reader.GetInt32(1));
            Collect(document.RootElement, plain, strangers);
        }

        Assert.True(records > 0, "The sample holds no record.");
        Assert.Empty(strangers);
    }

    /// <summary>Walks a JSON value and lists the strings that the plain text does not hold.</summary>
    private static void Collect(JsonElement element, string plain, List<string> strangers)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    Collect(property.Value, plain, strangers);
                }

                break;
            case JsonValueKind.Array:
                foreach (JsonElement item in element.EnumerateArray())
                {
                    Collect(item, plain, strangers);
                }

                break;
            case JsonValueKind.String:
                string text = element.GetString() ?? string.Empty;
                if (text.Length > 0 && !string.Equals(text, InventedNote, StringComparison.Ordinal) && !plain.Contains(text.Replace("'", "''", StringComparison.Ordinal), StringComparison.Ordinal))
                {
                    strangers.Add(text.Length > 40 ? text[..40] : text);
                }

                break;
            default:
                break;
        }
    }
}
