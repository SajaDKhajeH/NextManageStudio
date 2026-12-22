namespace Studio.Application.Features.Authentication.Commands.ChangePassword;

public record ChangePasswordCommand(string Password, string CurrentPassword = null) : IRequest<Result>;