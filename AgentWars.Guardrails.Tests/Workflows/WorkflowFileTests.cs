namespace AgentWars.Guardrails.Tests.Workflows;

/// <summary>Unit tests of the workflow text reader, on small texts.</summary>
/// <remarks>
/// <para>Purpose: The secrets check trusts <see cref="WorkflowFile"/>, so each form it reads needs its own test.</para>
/// <para>When to use: Runs with the guardrail tests.</para>
/// <para>Expected outcome: Each trigger form, comment, secret reference form, environment form and permission form is read as written.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WorkflowFileTests
{
    private const string Jobs = "jobs:\n  build:\n    runs-on: x\n    steps:\n      - run: echo\n";

    private static WorkflowFile Read(string head, string jobs = Jobs) => WorkflowFile.Parse("w.yml", head + "\n" + jobs);

    /// <summary>The scalar trigger form.</summary>
    [Fact]
    public void ReadsAScalarTrigger() => Assert.Equal(["push"], Read("on: push").Triggers);

    /// <summary>The list trigger form, with quotes.</summary>
    [Fact]
    public void ReadsAListOfTriggers() => Assert.Equal(["push", "pull_request"], Read("on: [push, \"pull_request\"]").Triggers);

    /// <summary>The block form, with filters beneath the triggers and a quoted key.</summary>
    [Fact]
    public void ReadsABlockOfTriggersAndAQuotedOn()
    {
        WorkflowFile file = Read("\"on\":\n  push:\n    tags: ['v*']\n  workflow_dispatch:\n");
        Assert.Equal(["push", "workflow_dispatch"], file.Triggers);
    }

    /// <summary>The block form written as a list.</summary>
    [Fact]
    public void ReadsABlockListOfTriggers() => Assert.Equal(["push", "schedule"], Read("on:\n  - push\n  - schedule").Triggers);

    /// <summary>An <c>on:</c> that cannot be read fails closed.</summary>
    [Fact]
    public void ThrowsForAnUnreadableOn()
    {
        Assert.Throws<InvalidDataException>(() => Read("on: {push: {}}"));
        Assert.Throws<InvalidDataException>(() => Read("on: [push"));
        Assert.Throws<InvalidDataException>(() => WorkflowFile.Parse("w.yml", Jobs));
    }

    /// <summary>A trigger name in a comment is not a trigger.</summary>
    [Fact]
    public void IgnoresComments()
    {
        WorkflowFile file = Read("on: push # pull_request\n# permissions: write-all\n# secrets.TOKEN", Jobs + "      # secrets here\n");
        Assert.Equal(["push"], file.Triggers);
        Assert.False(file.HoldsSecrets);
        Assert.False(file.HasTopLevelPermissions);
    }

    /// <summary>A hash inside quotes is text, not a comment.</summary>
    [Fact]
    public void KeepsAHashInsideQuotes()
    {
        Assert.True(Read("on: push", "jobs:\n  a:\n    steps:\n      - run: \"echo # ${{ secrets.X }}\"\n").HoldsSecrets);
    }

    /// <summary>Every form of a secret reference is found.</summary>
    [Theory]
    [InlineData("${{ secrets.TOKEN }}")]
    [InlineData("${{ secrets['TOKEN'] }}")]
    [InlineData("${{ toJSON(secrets) }}")]
    [InlineData("${{ SECRETS.TOKEN }}")]
    [InlineData("${{ Secrets['TOKEN'] }}")]
    public void FindsEveryFormOfASecretReference(string reference)
    {
        Assert.True(Read("on: push", $"jobs:\n  a:\n    steps:\n      - run: {reference}\n").Jobs[0].HoldsSecrets);
    }

    /// <summary>A <c>#</c> line in a run block is script text that GitHub expands, so an expression there counts, tied to its job.</summary>
    [Fact]
    public void FindsASecretExpressionInARunBlockComment()
    {
        WorkflowFile file = Read("on: push", "jobs:\n  a:\n    steps:\n      - run: |\n          echo one\n          # ${{ secrets.TOKEN }}\n  b:\n    steps: []\n");
        Assert.True(file.HoldsSecrets);
        Assert.Equal([true, false], file.Jobs.Select(job => job.HoldsSecrets));
        Assert.False(file.HoldsSecretsOutsideJobs);
    }

    /// <summary>A reference outside the jobs is found as such.</summary>
    [Fact]
    public void FindsSecretsOutsideTheJobs() => Assert.True(Read("on: push\nenv:\n  A: ${{ secrets.X }}").HoldsSecretsOutsideJobs);

    /// <summary>A call with <c>secrets: inherit</c> is a secret reference.</summary>
    [Fact]
    public void FindsSecretsInherit()
    {
        WorkflowFile file = Read("on: push", "jobs:\n  a:\n    uses: o/r/.github/workflows/x.yml@v1\n    secrets: inherit\n");
        Assert.True(file.HoldsSecrets);
        Assert.True(file.Jobs[0].HoldsSecrets);
    }

    /// <summary>Permissions are read at the top level and in jobs, in scalar, flow and block forms.</summary>
    [Fact]
    public void ReadsPermissionsAtEveryLevel()
    {
        WorkflowFile file = Read("on: push\npermissions: read-all", "jobs:\n  a:\n    permissions:\n      contents: write\n      id-token: write\n    steps: []\n  b:\n    permissions: {contents: read}\n    steps: []\n");
        Assert.True(file.HasTopLevelPermissions);
        Assert.Equal(["read-all", "write", "write", "read"], file.PermissionValues);
        Assert.Equal(["read-all"], file.TopLevelPermissionValues);
        Assert.Equal(["write", "write"], file.Jobs[0].PermissionValues);
        Assert.Equal(["read"], file.Jobs[1].PermissionValues);
    }

    /// <summary>A job without its own permissions key has none, and a key deeper in the job is not the job's.</summary>
    [Fact]
    public void ReadsNoPermissionsForAJobWithoutItsOwnKey()
    {
        WorkflowFile file = Read("on: push\npermissions:\n  contents: read", "jobs:\n  a:\n    steps:\n      - with:\n          permissions: write\n");
        Assert.Empty(file.Jobs[0].PermissionValues);
        Assert.Equal(["read"], file.TopLevelPermissionValues);
    }

    /// <summary>A file without a top-level permissions key says so, even when a job has one.</summary>
    [Fact]
    public void ReportsMissingTopLevelPermissions()
    {
        Assert.False(Read("on: push", "jobs:\n  a:\n    permissions:\n      contents: read\n    steps: []\n").HasTopLevelPermissions);
    }

    /// <summary>A local reusable workflow is found.</summary>
    [Fact]
    public void FindsALocalReusableWorkflow()
    {
        Assert.True(Read("on: push", "jobs:\n  a:\n    uses: ./.github/workflows/other.yml\n").UsesLocalWorkflow);
        Assert.False(Read("on: push", "jobs:\n  a:\n    steps:\n      - uses: actions/checkout@v7\n").UsesLocalWorkflow);
    }

    /// <summary>Both forms of <c>environment:</c> are read, and a job's secrets are tied to the job.</summary>
    [Fact]
    public void ReadsBothFormsOfEnvironmentPerJob()
    {
        WorkflowFile file = Read(
            "on: push",
            "jobs:\n  a:\n    environment: release\n    steps:\n      - run: ${{ secrets.X }}\n  b:\n    environment:\n      name: other\n      url: u\n    steps: []\n  c:\n    steps:\n      - env:\n          environment: no\n");
        Assert.Equal(["a", "b", "c"], file.Jobs.Select(job => job.Name));
        Assert.Equal(["release", "other", null], file.Jobs.Select(job => job.Environment));
        Assert.Equal([true, false, false], file.Jobs.Select(job => job.HoldsSecrets));
        Assert.False(file.HoldsSecretsOutsideJobs);
    }

    /// <summary>An environment block without a name fails closed.</summary>
    [Fact]
    public void ThrowsForAnUnreadableEnvironment()
    {
        Assert.Throws<InvalidDataException>(() => Read("on: push", "jobs:\n  a:\n    environment:\n      url: u\n    steps: []\n"));
    }
}
