using Dipemat.Infrastructure.Persistence;
using Dipemat.Tests.Fixtures;
using Dipemat.Worker;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dipemat.Tests.Api;

/// <summary>Production everywhere: the framework would validate by itself only in Development.</summary>
public class HostWiringTests
{
    private sealed class NotRegistered;

    private sealed class NeedsMissingService(NotRegistered missing)
    {
        public NotRegistered Missing => missing;
    }

    private sealed class ScopedDependency;

    private sealed class SingletonCapturingScoped(ScopedDependency dependency)
    {
        public ScopedDependency Dependency => dependency;
    }

    public static TheoryData<string> BrokenRegistrations => ["unresolvable", "captured-scope"];

    private static void Break(IServiceCollection services, string kind)
    {
        if (kind == "unresolvable")
        {
            services.AddSingleton<NeedsMissingService>();
        }
        else
        {
            services.AddScoped<ScopedDependency>();
            services.AddSingleton<SingletonCapturingScoped>();
        }
    }

    [Fact]
    public void Api_container_builds_and_Mediator_is_scoped()
    {
        using var factory = new ApiFactory();

        using var scope = factory.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ISender>());
        Assert.Throws<InvalidOperationException>(() => factory.Services.GetRequiredService<ISender>());
    }

    [Fact]
    public void Worker_container_builds_and_Mediator_is_scoped()
    {
        using var host = WorkerBuilder().Build();

        using var scope = host.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ISender>());
        Assert.Throws<InvalidOperationException>(() => host.Services.GetRequiredService<ISender>());
    }

    [Theory]
    [MemberData(nameof(BrokenRegistrations))]
    public void Api_startup_fails_on_broken_wiring(string kind)
    {
        using var factory = new ApiFactory(configureServices: services => Break(services, kind));

        var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains(kind == "unresolvable" ? nameof(NotRegistered) : nameof(ScopedDependency), exception.ToString());
    }

    [Theory]
    [MemberData(nameof(BrokenRegistrations))]
    public void Worker_startup_fails_on_broken_wiring(string kind)
    {
        var builder = WorkerBuilder();
        Break(builder.Services, kind);

        var exception = Assert.ThrowsAny<Exception>(() => builder.Build());

        Assert.Contains(kind == "unresolvable" ? nameof(NotRegistered) : nameof(ScopedDependency), exception.ToString());
    }

    [Fact]
    public async Task Invalid_message_never_reaches_its_handler_in_the_Api()
    {
        using var factory = new ApiFactory();
        using var scope = factory.Services.CreateScope();

        await AssertPipelineValidates(scope.ServiceProvider);
    }

    [Fact]
    public async Task Invalid_message_never_reaches_its_handler_in_the_Worker()
    {
        var builder = WorkerBuilder();
        builder.Services.AddSingleton<ProbeCounter>();
        builder.Services.AddScoped<IValidator<ProbeCommand>, ProbeValidator>();
        using var host = builder.Build();
        using var scope = host.Services.CreateScope();

        await AssertPipelineValidates(scope.ServiceProvider);
    }

    private static async Task AssertPipelineValidates(IServiceProvider services)
    {
        var token = TestContext.Current.CancellationToken;
        var counter = services.GetRequiredService<ProbeCounter>();

        var exception = await Assert.ThrowsAsync<ValidationException>(
            async () => await ProbePipeline.SendAsync(services, new ProbeCommand("", 0), token));

        Assert.Equal(2, exception.Errors.Count());
        Assert.Equal(0, counter.Handled);

        await ProbePipeline.SendAsync(services, new ProbeCommand("Ada", 30), token);
        Assert.Equal(1, counter.Handled);
    }

    private static HostApplicationBuilder WorkerBuilder() => WorkerHost.CreateBuilder(
    [
        "--environment=Production",
        $"--{DatabaseOptions.ConnectionStringKey}={PostgresFixture.Unreachable}",
    ]);
}
