using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NeighborGoods.Api.Infrastructure.Scheduling;

namespace NeighborGoods.Api.Tests;

[Collection("ListingApiTests")]
public sealed class HostedServicesRegistrationTests(SqlServerContainerFixture fixture)
{
    [Fact]
    public void Program_DoesNotRegisterScheduledJobs_InTests()
    {
        using var factory = new ListingApiFactory(fixture.ConnectionString);

        var hostedServices = factory.Services.GetServices<IHostedService>();

        Assert.DoesNotContain(hostedServices, s => s is ScheduledJobsWorker);
    }

    [Fact]
    public async Task ScheduledJobs_RunWithApiServices()
    {
        using var factory = new ListingApiFactory(fixture.ConnectionString);
        var jobs = ScheduledJobsServiceCollectionExtensions.CreateJobs(
            new ScheduledJobsOptions { ListingExpiryEnabled = true });

        foreach (var job in jobs)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            await job.RunAsync(scope.ServiceProvider, CancellationToken.None);
        }

        var badgeJob = jobs.Single(job => job.Name == "QuickResponderBadge");
        await using var checkScope = factory.Services.CreateAsyncScope();
        Assert.False(await badgeJob.IsOverdueAsync!(
            checkScope.ServiceProvider,
            badgeJob.GetPreviousRunUtc(DateTime.UtcNow),
            CancellationToken.None));
    }
}

public sealed class ScheduledJobsTests
{
    [Theory]
    [InlineData("Production", null, true)]
    [InlineData("Development", null, false)]
    [InlineData("Production", "false", false)]
    [InlineData("Development", "true", true)]
    public void AddScheduledJobs_RespectsEnvironmentAndOverride(string environment, string? enabled, bool expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ScheduledJobs:Enabled"] = enabled })
            .Build();
        var services = new ServiceCollection();

        services.AddScheduledJobs(configuration, new FakeEnvironment(environment));

        Assert.Equal(expected, services.Any(d => d.ImplementationType == typeof(ScheduledJobsWorker)));
    }

    [Fact]
    public void CreateJobs_KeepsListingExpiryDisabledByDefault()
    {
        var jobs = ScheduledJobsServiceCollectionExtensions.CreateJobs(new ScheduledJobsOptions());

        Assert.Equal(
            ["UnreadMessageEmail", "UnreadMessageLine", "LinePreferencePush", "PurchaseRequestExpiration", "QuickResponderBadge"],
            jobs.Select(job => job.Name));
    }

    [Fact]
    public void Schedule_IsAlignedToUtc()
    {
        var jobs = ScheduledJobsServiceCollectionExtensions.CreateJobs(new ScheduledJobsOptions());
        var now = new DateTime(2026, 12, 28, 3, 7, 30, DateTimeKind.Utc);

        Assert.Equal(
            new DateTime(2026, 12, 28, 3, 10, 0, DateTimeKind.Utc),
            jobs.Single(job => job.Name == "UnreadMessageLine").GetNextRunUtc(now));
        Assert.Equal(
            new DateTime(2026, 12, 29, 2, 0, 0, DateTimeKind.Utc),
            jobs.Single(job => job.Name == "QuickResponderBadge").GetNextRunUtc(now));
        Assert.Equal(
            new DateTime(2026, 12, 28, 2, 0, 0, DateTimeKind.Utc),
            jobs.Single(job => job.Name == "QuickResponderBadge").GetNextRunUtc(now.AddHours(-2)));
    }

    [Fact]
    public async Task Worker_KeepsRunningAfterFailure()
    {
        var runs = 0;
        var secondRun = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var job = new ScheduledJob("Failing", TimeSpan.FromMilliseconds(50), (_, _) =>
        {
            if (Interlocked.Increment(ref runs) >= 2)
            {
                secondRun.TrySetResult();
            }

            throw new InvalidOperationException("boom");
        });

        await using var provider = new ServiceCollection().AddLogging().BuildServiceProvider();
        using var worker = new ScheduledJobsWorker(
            [job],
            provider.GetRequiredService<IServiceScopeFactory>(),
            provider.GetRequiredService<ILogger<ScheduledJobsWorker>>());

        await worker.StartAsync(CancellationToken.None);
        await secondRun.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await worker.StopAsync(CancellationToken.None);

        Assert.True(worker.ExecuteTask!.IsCompletedSuccessfully);
    }

    private sealed class FakeEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
