using System.Data;

namespace Studio.Application.Common;

public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}
