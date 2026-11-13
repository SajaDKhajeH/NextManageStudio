using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Studio.Application.Features.Costs.Commands.CreateCost;
using Studio.Application.Features.Costs.Commands.UpdateCost;
using Studio.Application.Features.Invoices.Commands.CreateInvoice;
using Studio.Application.Features.Invoices.Commands.UpdateInvoice;

namespace Studio.UnitTests.Validation;

/// <summary>
/// APP-303: MS DI does not resolve contravariant validators, so a validator must target its exact command type —
/// otherwise the command runs unvalidated (Update) and another runs twice (Create).
/// </summary>
public class ValidatorRegistrationTests
{
    private static readonly IServiceCollection Services =
        new ServiceCollection().AddValidatorsFromAssembly(typeof(CreateInvoiceCommand).Assembly);

    private static int Count<T>() => Services.Count(d => d.ServiceType == typeof(IValidator<T>));

    [Fact]
    public void Invoice_and_cost_commands_have_exactly_one_validator()
    {
        Assert.Equal(1, Count<CreateInvoiceCommand>());
        Assert.Equal(1, Count<UpdateInvoiceCommand>());
        Assert.Equal(1, Count<CreateCostCommand>());
        Assert.Equal(1, Count<UpdateCostCommand>());
    }

    [Fact]
    public void No_request_has_more_than_one_validator()
    {
        var duplicated = Services
            .Where(d => d.ServiceType.IsGenericType && d.ServiceType.GetGenericTypeDefinition() == typeof(IValidator<>))
            .GroupBy(d => d.ServiceType.GetGenericArguments()[0])
            .Where(g => g.Count() > 1 && g.Key.GetInterfaces().Any(i => i == typeof(IBaseRequest)))
            .Select(g => g.Key.Name)
            .ToList();

        Assert.Empty(duplicated);
    }
}
