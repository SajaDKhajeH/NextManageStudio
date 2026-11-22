namespace Studio.Application.Features.Authentication.Commands.ChangePassword;

public record ChangePasswordCommand(string Password) : IRequest<Result>;