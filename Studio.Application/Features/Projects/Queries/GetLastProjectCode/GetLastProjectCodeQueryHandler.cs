namespace Studio.Application.Features.Projects.Queries.GetLastProjectCode;

public class GetLastProjectCodeQueryHandler(
    IStudioUnitOfWork uow
) : IRequestHandler<GetLastProjectCodeQuery, Result<string>>
{
    public async Task<Result<string>> Handle(GetLastProjectCodeQuery request, CancellationToken ct)
    {
        // Get the last numeric code
        var lastCode = await uow.Projects
            .Where(x => x.Code != null)
            .OrderByDescending(x => x.Code!.Length)
            .ThenByDescending(x => x.Code)
            .Select(x => x.Code)
            .FirstOrDefaultAsync(ct);

        if (string.IsNullOrEmpty(lastCode))
        {
            return Result<string>.Ok("1000");
        }

        if (int.TryParse(lastCode, out int number))
        {
            var nextNumber = number + 1;
            return Result<string>.Ok(nextNumber.ToString());
        }

        return Result<string>.Ok("unknown");

        //// Parse numeric code and increment
        //if (int.TryParse(lastCode, out int number))
        //{
        //    var nextNumber = number + 1;
        //    return Result<string>.Ok(nextNumber.ToString());
        //}

        //// If last code is not numeric, find the highest numeric code
        //var maxNumericCode = uow.Projects
        //    .Where(x => x.Code != null && x.Code != "")
        //    .AsEnumerable()
        //    .Where(x => int.TryParse(x.Code, out _))
        //    .Select(x => int.Parse(x.Code))
        //    .DefaultIfEmpty(999)
        //    .Max();

        //return Result<string>.Ok((maxNumericCode + 1).ToString());
    }
}
