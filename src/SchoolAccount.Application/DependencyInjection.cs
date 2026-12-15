using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SchoolAccount.Application.Abstractions.Behaviours;
using SchoolAccount.Application.Abstractions.Messaging;
using SchoolAccount.Application.Organisations;

namespace SchoolAccount.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.Scan(scan =>
            scan.FromAssembliesOf(typeof(DependencyInjection))
                .AddClasses(
                    classes => classes.AssignableTo(typeof(IQueryHandler<,>)),
                    publicOnly: false
                )
                .AsImplementedInterfaces()
                .WithScopedLifetime()
                .AddClasses(
                    classes => classes.AssignableTo(typeof(ICommandHandler<>)),
                    publicOnly: false
                )
                .AsImplementedInterfaces()
                .WithScopedLifetime()
                .AddClasses(
                    classes => classes.AssignableTo(typeof(ICommandHandler<,>)),
                    publicOnly: false
                )
                .AsImplementedInterfaces()
                .WithScopedLifetime()
        );

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IOrganisationResolver, OrganisationResolver>();

        services.TryDecorate(
            typeof(ICommandHandler<>),
            typeof(ValidationDecorator.CommandBaseHandler<>)
        );

        services.TryDecorate(
            typeof(ICommandHandler<,>),
            typeof(ValidationDecorator.CommandHandler<,>)
        );

        services.TryDecorate(
            typeof(ICommandHandler<>),
            typeof(LoggingDecorator.CommandBaseHandler<>)
        );

        services.TryDecorate(
            typeof(ICommandHandler<,>),
            typeof(LoggingDecorator.CommandHandler<,>)
        );

        services.TryDecorate(typeof(IQueryHandler<,>), typeof(LoggingDecorator.QueryHandler<,>));

        return services;
    }
}
