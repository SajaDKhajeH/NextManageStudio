using Studio.Domain.Enums;

namespace Studio.Application.Features.Authentication.Commands.UserRegister;

public record UserRegisterCommand(
     string FirstName,
     string LastName,
     bool Active,
     Gender Gender,
     string Mobile,
     string TelNumber,
     string UserName,
     string Password,
     int? MaxDiscount,
     short Role,
     string Desc,
     string Address
) : IRequest<Guid>;