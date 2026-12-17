using Azure.Core;
using Azure.Data.Tables;
using Azure.Identity;
using Azure.Storage.Blobs;
using Dfe.TramsDataApi.Client.Extensions;
using GovUK.Dfe.AcademiesApi.Client;
using GovUK.Dfe.AcademiesApi.Client.Contracts;
using Microsoft.Extensions.Azure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SchoolAccount.Application.Abstractions.Clients.Academies;
using SchoolAccount.Application.Abstractions.Clients.Collect;
using SchoolAccount.Application.Abstractions.Clients.Feedback;
using SchoolAccount.Application.Abstractions.Clients.Guidance;
using SchoolAccount.Application.Abstractions.Clients.RegisteredUsers;
using SchoolAccount.Infrastructure.Clients.Academies;
using SchoolAccount.Infrastructure.Clients.Azure;
using SchoolAccount.Infrastructure.Clients.Collect;
using SchoolAccount.Infrastructure.Clients.Guidance;
using SchoolAccount.Infrastructure.Config;

namespace SchoolAccount.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddServices().AddHealthChecks();
        services.AddCollectApiClient(configuration);
        services.AddGuidanceClient(configuration);
        services.AddAcademiesApi(configuration);
        services.AddAzureTableClient(configuration);

        return services;
    }

    private static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        return services;
    }

    private static void AddCollectApiClient(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<CommonApiConfig>()
            .Bind(configuration.GetSection(CommonApiConfig.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<ICollectApiClient, CollectApiClient>(
            (serviceProvider, client) =>
            {
                var config = serviceProvider.GetRequiredService<IOptions<CommonApiConfig>>().Value;
                client.BaseAddress = new Uri(config.CollectApiUrl);
            }
        );
    }

    private static void AddGuidanceClient(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<GuidanceConfig>()
            .Bind(configuration.GetSection(GuidanceConfig.SectionName));

        services.AddSingleton<TokenCredential>(
            new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned)
        );
        services.AddSingleton(new BlobClientOptions());
        services.AddSingleton<IGuidanceClient, BlobStorageGuidanceClient>();
    }

    private static void AddAcademiesApi(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddAcademiesApiClient<IEstablishmentsV4Client, EstablishmentsV4Client>(
            configuration
        );
        services.AddAcademiesApiClient<ITrustsV4Client, TrustsV4Client>(configuration);
        services.AddScoped<IAcademiesApiClient, AcademiesApiClient>();
    }

    private static void AddAzureTableClient(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<AzureConfig>()
            .Bind(configuration.GetSection(AzureConfig.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAzureClients(clientBuilder =>
        {
            clientBuilder.AddClient<TableClient, TableClientOptions>(
                (options, provider) =>
                {
                    var config = provider.GetRequiredService<IOptions<AzureConfig>>().Value;

                    return new TableClient(
                        config.TableStorageConnectionString,
                        "SchoolAccountFeedback",
                        options
                    );
                }
            );

            clientBuilder
                .AddClient<TableClient, TableClientOptions>(
                    (options, provider) =>
                    {
                        var config = provider.GetRequiredService<IOptions<AzureConfig>>().Value;

                        return new TableClient(
                            config.TableStorageConnectionString,
                            RegisteredUsersTableClient.TableName,
                            options
                        );
                    }
                )
                .WithName(RegisteredUsersTableClient.TableName);
        });

        services.AddScoped<IFeedbackClient, AzureTableClient>();
        services.AddScoped<IRegisteredUsersClient, RegisteredUsersTableClient>();
    }
}
