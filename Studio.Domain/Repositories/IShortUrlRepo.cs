namespace Studio.Domain.Repositories;

public interface IShortUrlRepo
{
    Task<string> GenerateUrlAsync<T>(T data, ShortUrlTypes shortUrlTypes, long? typeEntityId, CancellationToken ct);
}
