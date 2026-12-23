using LibrarySystem.Domain.Exceptions;
using Npgsql;

namespace LibrarySystem.Infrastructure.Persistence;

internal static class DatabaseOperation
{
    public static async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            return await operation();
        }
        catch (NpgsqlException exception)
        {
            throw new DataAccessException(innerException: exception);
        }
        catch (TimeoutException exception)
        {
            throw new DataAccessException(innerException: exception);
        }
    }

    public static Task ExecuteAsync(Func<Task> operation)
    {
        return ExecuteAsync(async () =>
        {
            await operation();
            return true;
        });
    }
}
