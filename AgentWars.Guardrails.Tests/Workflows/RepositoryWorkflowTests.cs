using System.Collections.Immutable;
using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.Workflows;

/// <summary>Checks that no workflow a pull request can start reads secrets.</summary>
/// <remarks>
/// <para>Purpose: A workflow that a stranger's pull request starts must never see a secret or hold a write permission. Signing will read secrets later, so the rule also pins any workflow that reads them to a protected environment.</para>
/// <para>When to use: Runs with the guardrail tests, over every <c>*.yml</c> and <c>*.yaml</c> in <c>.github/workflows</c>.</para>
/// <para>Expected outcome: Each failure names the file and the rule. Widening the list of allowed triggers is a reviewed change to this file.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RepositoryWorkflowTests
{
    private static readonly ImmutableHashSet<string> AllowedTriggers = ["pull_request", "push", "workflow_dispatch", "merge_group", "schedule"];

    private static ImmutableArray<WorkflowFile> Workflows()
    {
        string folder = Path.Combine(RepositoryFiles.Root(), ".github", "workflows");
        return
        [
            .. Directory.GetFiles(folder, "*.y*ml")
                .Where(path => path.EndsWith(".yml", StringComparison.Ordinal) || path.EndsWith(".yaml", StringComparison.Ordinal))
                .Order(StringComparer.Ordinal)
                .Select(path => WorkflowFile.Parse(Path.GetFileName(path), File.ReadAllText(path))),
        ];
    }

    private static bool StartsFromPullRequest(WorkflowFile file) => file.Triggers.Any(trigger => trigger is "pull_request" or "merge_group");

    /// <summary>The repository has workflows to check.</summary>
    [Fact]
    public void WorkflowsExist() => Assert.NotEmpty(Workflows());

    /// <summary>Each file declares top-level permissions and none uses <c>write-all</c>.</summary>
    [Fact]
    public void EveryWorkflowDeclaresPermissionsAndNoneIsWriteAll()
    {
        foreach (WorkflowFile file in Workflows())
        {
            Assert.True(file.HasTopLevelPermissions, $"{file.Name}: rule 'declare top-level permissions' failed.");
            Assert.DoesNotContain("write-all", file.PermissionValues);
        }
    }

    /// <summary>Only triggers from the allowed list exist, which shuts out every trigger that runs with secrets on an outsider's input.</summary>
    [Fact]
    public void EveryTriggerIsAllowed()
    {
        foreach (WorkflowFile file in Workflows())
        {
            foreach (string trigger in file.Triggers)
            {
                Assert.True(AllowedTriggers.Contains(trigger), $"{file.Name}: rule 'allowed triggers' failed for '{trigger}'.");
            }
        }
    }

    /// <summary>No workflow calls a local reusable workflow.</summary>
    [Fact]
    public void NoWorkflowCallsALocalReusableWorkflow()
    {
        foreach (WorkflowFile file in Workflows())
        {
            Assert.False(file.UsesLocalWorkflow, $"{file.Name}: rule 'no local reusable workflows' failed.");
        }
    }

    /// <summary>A workflow that a pull request or merge queue starts holds no secret and no write permission.</summary>
    [Fact]
    public void PullRequestWorkflowsHoldNoSecretsAndNoWritePermission()
    {
        foreach (WorkflowFile file in Workflows().Where(StartsFromPullRequest))
        {
            Assert.False(file.HoldsSecrets, $"{file.Name}: rule 'pull request workflows hold no secrets' failed.");
            Assert.DoesNotContain(file.PermissionValues, value => value.Contains("write", StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>A workflow that reads secrets does so only in jobs of the <c>release</c> environment, and no pull request starts it.</summary>
    [Fact]
    public void SecretsAreReadOnlyInTheReleaseEnvironment()
    {
        foreach (WorkflowFile file in Workflows().Where(file => file.HoldsSecrets))
        {
            Assert.False(file.HoldsSecretsOutsideJobs, $"{file.Name}: rule 'secrets only inside jobs' failed.");
            Assert.False(StartsFromPullRequest(file), $"{file.Name}: rule 'secrets never with a pull request trigger' failed.");
            foreach (WorkflowJob job in file.Jobs)
            {
                Assert.True(job.Environment is null || job.Environment == "release", $"{file.Name}: rule 'environment is release' failed for job '{job.Name}'.");
                Assert.True(!job.HoldsSecrets || job.Environment == "release", $"{file.Name}: rule 'secrets need environment release' failed for job '{job.Name}'.");
            }
        }
    }

    /// <summary>The release workflow is never started by a pull request.</summary>
    [Fact]
    public void TheReleaseWorkflowIsNotStartedByAPullRequest()
    {
        foreach (WorkflowFile file in Workflows().Where(file => file.Name == "release.yml"))
        {
            Assert.False(StartsFromPullRequest(file), $"{file.Name}: rule 'release is not a pull request workflow' failed.");
        }
    }
}
