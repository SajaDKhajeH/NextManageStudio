namespace Studio.Domain.Repositories;

public interface IShortUrlRepo
{
    Task<string> GenerateUrlAsync<T>(T data, CancellationToken cancellationToken);
}
