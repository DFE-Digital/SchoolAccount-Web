using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using SchoolAccount.Application.Abstractions.Messaging;
using SchoolAccount.IntegrationTests.Common.Fakes;
using SchoolAccount.Web.Mvc.Features.Journey;

namespace SchoolAccount.IntegrationTests.Common.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Replaces the real query handler with <paramref name="handler"/>. The type arguments are
    /// inferred from it, so the closed generic handler type stays out of the test.
    /// </summary>
    public static IServiceCollection StubQueryHandler<TQuery, TResponse>(
        this IServiceCollection services,
        IQueryHandler<TQuery, TResponse> handler
    )
        where TQuery : IQuery<TResponse>
    {
        return services.AddScoped<IQueryHandler<TQuery, TResponse>>(_ => handler);
    }

    /// <summary>
    /// Replaces the real command handler with <paramref name="handler"/>. The type argument is
    /// inferred from it, so the closed generic handler type stays out of the test.
    /// </summary>
    public static IServiceCollection StubCommandHandler<TCommand>(
        this IServiceCollection services,
        ICommandHandler<TCommand> handler
    )
        where TCommand : ICommand
    {
        return services.AddScoped<ICommandHandler<TCommand>>(_ => handler);
    }

    /// <summary>
    /// Replaces the app's feature flag lookup with <paramref name="featureFlags"/>, which reports
    /// every flag as on unless the test has switched it off.
    /// </summary>
    /// <summary>
    /// Sets the current open census, which /Journey and sign-in open, rather than taking it from appsettings.
    /// </summary>
    public static IServiceCollection UseCurrentOpenCensus(
        this IServiceCollection services,
        string actionId
    )
    {
        return services.Replace(
            ServiceDescriptor.Singleton(
                Options.Create(new CensusSettings { CurrentOpenCensus = actionId })
            )
        );
    }

    public static IServiceCollection UseTestFeatureFlags(
        this IServiceCollection services,
        TestFeatureFlags featureFlags
    )
    {
        return services.Replace(
            ServiceDescriptor.Singleton<IFeatureDefinitionProvider>(featureFlags)
        );
    }
}
