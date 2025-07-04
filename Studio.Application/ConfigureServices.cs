using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Studio.Application.Common.Behaviours;
using Studio.Application.Features.Costs.Commands.UpdateCost;
using Studio.Domain.Events;
using System.Reflection;

namespace Studio.Application;

public static class ConfigureServices
{
    public static IServiceCollection RegisterApplicationServices(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));
        });
        services.AddTransient<IValidator<UpdateCostCommand>, UpdateCostCommandValidator>();
        services.AddLocalization(options => options.ResourcesPath = "Resources");

        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();


        return services;
    }
}