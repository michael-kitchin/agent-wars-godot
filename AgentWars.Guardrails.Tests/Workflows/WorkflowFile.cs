using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace AgentWars.Guardrails.Tests.Workflows;

/// <summary>One job of a workflow, as far as the secrets check needs it.</summary>
/// <param name="Name">The job's key under <c>jobs:</c>.</param>
/// <param name="Environment">The name of its <c>environment:</c>, or <see langword="null"/> when it has none.</param>
/// <param name="HoldsSecrets">Whether the job's text outside comments holds the word <c>secrets</c>.</param>
/// <param name="PermissionValues">The values of the job's own <c>permissions:</c> key, such as <c>write</c>, empty when it has none.</param>
public sealed record WorkflowJob(string Name, string? Environment, bool HoldsSecrets, ImmutableArray<string> PermissionValues);

/// <summary>A small text reader for one GitHub workflow file.</summary>
/// <remarks>
/// <para>Purpose: Answers only the questions of the secrets check: the triggers, the permissions at the top level and of each job, whether secrets are mentioned, whether a local reusable workflow is called, and the jobs with their environments. A YAML package would need a notices entry and does more than this needs.</para>
/// <para>When to use: Call <see cref="Parse"/> with a file's name and text.</para>
/// <para>Expected outcome: A reading of the file. Comments are a <c>#</c> at the start of a line or after a space, outside quotes, and are not read, with one exception: a comment that holds a <c>${{ }}</c> expression naming <c>secrets</c> counts as a secret reference. A <c>#</c> line inside a <c>run: |</c> block is script text that GitHub expands, and this reader cannot tell it from a comment, so it fails closed.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> when an <c>on:</c> key, a job or an <c>environment:</c> block cannot be read, so that the check fails closed.</para>
/// </remarks>
public sealed partial class WorkflowFile
{
    private WorkflowFile(string name)
    {
        Name = name;
    }

    /// <summary>The file's name, for messages.</summary>
    public string Name { get; }

    /// <summary>The trigger names under the top-level <c>on:</c> key.</summary>
    public ImmutableArray<string> Triggers { get; private set; } = [];

    /// <summary>Whether a top-level <c>permissions:</c> key exists.</summary>
    public bool HasTopLevelPermissions { get; private set; }

    /// <summary>Every permission value in the file, at the top level and in jobs, including <c>read-all</c> and <c>write-all</c>.</summary>
    public ImmutableArray<string> PermissionValues { get; private set; } = [];

    /// <summary>The values of the top-level <c>permissions:</c> key alone, which every job without its own key takes.</summary>
    public ImmutableArray<string> TopLevelPermissionValues { get; private set; } = [];

    /// <summary>Whether the text outside comments holds the word <c>secrets</c> anywhere, in any case, or a comment holds an expression that names it.</summary>
    public bool HoldsSecrets { get; private set; }

    /// <summary>Whether the word <c>secrets</c> appears outside the <c>jobs:</c> section.</summary>
    public bool HoldsSecretsOutsideJobs { get; private set; }

    /// <summary>Whether a <c>uses:</c> names a reusable workflow of this repository.</summary>
    public bool UsesLocalWorkflow { get; private set; }

    /// <summary>The jobs, with their environments.</summary>
    public ImmutableArray<WorkflowJob> Jobs { get; private set; } = [];

    // GitHub reads context names in expressions without regard to case, so SECRETS.X and Secrets.X count too.
    [GeneratedRegex(@"\bsecrets\b", RegexOptions.IgnoreCase)]
    private static partial Regex SecretsWord();

    [GeneratedRegex(@"\$\{\{[^}]*\bsecrets\b", RegexOptions.IgnoreCase)]
    private static partial Regex SecretsExpression();

    [GeneratedRegex(@"^(?<key>""[^""]*""|'[^']*'|[A-Za-z0-9_.-]+)\s*:(?:\s+(?<value>.*)|\s*)$")]
    private static partial Regex KeyLine();

    [GeneratedRegex(@"^uses\s*:\s*[""']?\./\.github/workflows/")]
    private static partial Regex LocalWorkflowUse();

    private sealed record Line(int Indent, string Text, bool MentionsSecrets);

    /// <summary>Reads a workflow file.</summary>
    /// <param name="name">The file's name, for messages.</param>
    /// <param name="text">The file's text.</param>
    /// <exception cref="InvalidDataException">The file's <c>on:</c>, a job or an <c>environment:</c> cannot be read.</exception>
    public static WorkflowFile Parse(string name, string text)
    {
        List<Line> lines = [];
        bool pendingSecrets = false;
        foreach (string raw in text.Replace("\r", string.Empty, StringComparison.Ordinal).Split('\n'))
        {
            string code = StripComment(raw);
            bool commentNamesSecrets = SecretsExpression().IsMatch(raw[code.Length..]);
            if (code.Trim().Length == 0)
            {
                // A comment line's expression belongs to the line above it, as in a run block, or to the first line when none is above.
                if (commentNamesSecrets && lines.Count > 0)
                {
                    lines[^1] = lines[^1] with { MentionsSecrets = true };
                }
                else
                {
                    pendingSecrets |= commentNamesSecrets;
                }

                continue;
            }

            if (code.TrimStart(' ').StartsWith('\t'))
            {
                throw new InvalidDataException($"{name}: a tab in the indentation cannot be read.");
            }

            int indent = code.Length - code.TrimStart(' ').Length;
            lines.Add(new Line(indent, code.Trim(), pendingSecrets || commentNamesSecrets || SecretsWord().IsMatch(code)));
            pendingSecrets = false;
        }

        WorkflowFile file = new(name);
        file.ReadTriggers(lines);
        file.ReadPermissions(lines);
        file.ReadJobs(lines);
        file.UsesLocalWorkflow = lines.Any(line => LocalWorkflowUse().IsMatch(line.Text.TrimStart('-', ' ')));
        file.HoldsSecrets = lines.Any(line => line.MentionsSecrets);
        return file;
    }

    private static string StripComment(string line)
    {
        char quote = '\0';
        for (int index = 0; index < line.Length; index++)
        {
            char current = line[index];
            if (quote != '\0')
            {
                quote = current == quote ? '\0' : quote;
            }
            else if (current is '"' or '\'')
            {
                quote = current;
            }
            else if (current == '#' && (index == 0 || char.IsWhiteSpace(line[index - 1])))
            {
                return line[..index];
            }
        }

        return line;
    }

    private static string Unquote(string value)
    {
        string trimmed = value.Trim();
        return trimmed.Length >= 2 && trimmed[0] == trimmed[^1] && trimmed[0] is '"' or '\'' ? trimmed[1..^1] : trimmed;
    }

    private static (string Key, string Value)? TryKey(Line line)
    {
        Match match = KeyLine().Match(line.Text);
        return match.Success ? (Unquote(match.Groups["key"].Value), match.Groups["value"].Value.Trim()) : null;
    }

    private static List<Line> Children(List<Line> lines, int parentIndex)
    {
        List<Line> children = [];
        for (int index = parentIndex + 1; index < lines.Count && lines[index].Indent > lines[parentIndex].Indent; index++)
        {
            children.Add(lines[index]);
        }

        return children;
    }

    private void ReadTriggers(List<Line> lines)
    {
        int onIndex = lines.FindIndex(line => line.Indent == 0 && TryKey(line) is ("on", _));
        if (onIndex < 0)
        {
            throw new InvalidDataException($"{Name}: no top-level 'on:' key was found.");
        }

        string value = TryKey(lines[onIndex])!.Value.Value;
        if (value.StartsWith('['))
        {
            if (!value.EndsWith(']'))
            {
                throw new InvalidDataException($"{Name}: the 'on:' list cannot be read.");
            }

            Triggers = [.. value[1..^1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Unquote)];
        }
        else if (value.Length > 0 && !value.StartsWith('{'))
        {
            Triggers = [Unquote(value)];
        }
        else if (value.Length == 0)
        {
            List<Line> children = Children(lines, onIndex);
            if (children.Count == 0)
            {
                throw new InvalidDataException($"{Name}: the 'on:' key has no triggers.");
            }

            int level = children[0].Indent;
            Triggers =
            [
                .. children.Where(child => child.Indent == level).Select(child => ReadTriggerName(child)),
            ];
        }
        else
        {
            throw new InvalidDataException($"{Name}: the 'on:' map written in braces cannot be read.");
        }
    }

    private string ReadTriggerName(Line child)
    {
        if (child.Text.StartsWith("- ", StringComparison.Ordinal))
        {
            return Unquote(child.Text[2..]);
        }

        return TryKey(child)?.Key ?? throw new InvalidDataException($"{Name}: a trigger under 'on:' cannot be read.");
    }

    private void ReadPermissions(List<Line> lines)
    {
        List<string> values = [];
        List<string> topLevel = [];
        for (int index = 0; index < lines.Count; index++)
        {
            if (TryKey(lines[index]) is not ("permissions", _))
            {
                continue;
            }

            List<string> found = PermissionValuesAt(lines, index);
            values.AddRange(found);
            if (lines[index].Indent == 0)
            {
                HasTopLevelPermissions = true;
                topLevel.AddRange(found);
            }
        }

        PermissionValues = [.. values];
        TopLevelPermissionValues = [.. topLevel];
    }

    // The values of the permissions key on the line at index, in its scalar, flow or block form, without empty ones.
    private static List<string> PermissionValuesAt(List<Line> lines, int index)
    {
        string value = TryKey(lines[index])!.Value.Value;
        IEnumerable<string> values;
        if (value.Length == 0)
        {
            values = Children(lines, index).Select(child => TryKey(child)?.Value).OfType<string>().Select(Unquote);
        }
        else if (value.StartsWith('{'))
        {
            values = value.Trim('{', '}', ' ').Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(pair => Unquote(pair[(pair.IndexOf(':', StringComparison.Ordinal) + 1)..]));
        }
        else
        {
            values = [Unquote(value)];
        }

        return [.. values.Where(item => item.Length > 0)];
    }

    // The values of a job's own permissions key, which sits at the level of the job's other keys.
    private static ImmutableArray<string> JobPermissionValues(List<Line> body)
    {
        int index = body.FindIndex(line => line.Indent == body[0].Indent && TryKey(line) is ("permissions", _));
        return index < 0 ? [] : [.. PermissionValuesAt(body, index)];
    }

    private void ReadJobs(List<Line> lines)
    {
        int jobsIndex = lines.FindIndex(line => line.Indent == 0 && TryKey(line) is ("jobs", _));
        if (jobsIndex < 0)
        {
            throw new InvalidDataException($"{Name}: no top-level 'jobs:' key was found.");
        }

        List<Line> section = Children(lines, jobsIndex);
        if (section.Count == 0)
        {
            throw new InvalidDataException($"{Name}: 'jobs:' holds no job.");
        }

        HoldsSecretsOutsideJobs = lines
            .Where((_, position) => position <= jobsIndex || position > jobsIndex + section.Count)
            .Any(line => line.MentionsSecrets);
        int level = section[0].Indent;
        List<WorkflowJob> jobs = [];
        for (int start = 0; start < section.Count; start++)
        {
            if (section[start].Indent != level)
            {
                continue;
            }

            string jobName = TryKey(section[start])?.Key ?? throw new InvalidDataException($"{Name}: a job under 'jobs:' cannot be read.");
            int end = start + 1;
            while (end < section.Count && section[end].Indent > level)
            {
                end++;
            }

            List<Line> body = section.GetRange(start + 1, end - start - 1);
            ImmutableArray<string> permissions = body.Count == 0 ? [] : JobPermissionValues(body);
            jobs.Add(new WorkflowJob(jobName, ReadEnvironment(jobName, body), body.Any(line => line.MentionsSecrets), permissions));
        }

        Jobs = [.. jobs];
    }

    private string? ReadEnvironment(string jobName, List<Line> body)
    {
        if (body.Count == 0)
        {
            return null;
        }

        int level = body[0].Indent;
        for (int index = 0; index < body.Count; index++)
        {
            if (body[index].Indent != level || TryKey(body[index]) is not ("environment", string value))
            {
                continue;
            }

            if (value.Length > 0 && !value.StartsWith('{'))
            {
                return Unquote(value);
            }

            Match inline = Regex.Match(value, @"name\s*:\s*(?<name>[^,}]+)");
            if (value.Length > 0 && inline.Success)
            {
                return Unquote(inline.Groups["name"].Value);
            }

            List<Line> children = Children(body, index);
            string? named = children.Select(child => TryKey(child)).FirstOrDefault(key => key is ("name", _))?.Value;
            return value.Length == 0 && named is not null
                ? Unquote(named)
                : throw new InvalidDataException($"{Name}: the environment of job '{jobName}' cannot be read.");
        }

        return null;
    }
}
