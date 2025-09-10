namespace Studio.Application.Features.Notification.Commands.QueueBirthdayGreetings;
public record QueueBirthdayGreetingsCommand(DateOnly JobDate) : IRequest<Result<int>>;
