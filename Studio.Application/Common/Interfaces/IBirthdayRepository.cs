using Studio.Application.Common.Abstractions;

namespace Studio.Application.Common.Interfaces;

public interface IBirthdayRepository
{
    Task<IReadOnlyList<BirthdayRecipient>> GetTodaysBirthdaysAsync(
        DateOnly today,
        CancellationToken cancellationToken = default);
}
