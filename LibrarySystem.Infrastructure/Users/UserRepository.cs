using LibrarySystem.Domain.Exceptions;
using LibrarySystem.Domain.Users;
using LibrarySystem.Infrastructure.Persistence;
using Npgsql;

namespace LibrarySystem.Infrastructure.Users;

internal sealed class UserRepository(NpgsqlDataSource dataSource) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, full_name, email, password_hash, role, created_at
            FROM users WHERE id = @value;
            """;

        return GetAsync(sql, id, cancellationToken);
    }

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        const string sql = """
            SELECT id, full_name, email, password_hash, role, created_at
            FROM users WHERE email = @value;
            """;

        return GetAsync(sql, email.Trim().ToLowerInvariant(), cancellationToken);
    }

    private Task<User?> GetAsync(string sql, object value, CancellationToken cancellationToken)
    {
        return DatabaseOperation.ExecuteAsync<User?>(async () =>
        {
            await using var command = dataSource.CreateCommand(sql);
            command.Parameters.AddWithValue("value", value);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken) ? UserMapper.Map(reader) : null;
        });
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        EntityInsertDefaults.Apply(user);

        return DatabaseOperation.ExecuteAsync(async () =>
        {
            const string sql = """
                INSERT INTO users (id, full_name, email, password_hash, role, created_at)
                VALUES (@id, @full_name, @email, @password_hash, @role, @created_at);
                """;

            await using var command = dataSource.CreateCommand(sql);
            command.Parameters.AddWithValue("id", user.Id);
            command.Parameters.AddWithValue("full_name", user.FullName);
            command.Parameters.AddWithValue("email", user.Email);
            command.Parameters.AddWithValue("password_hash", user.PasswordHash);
            command.Parameters.AddWithValue("role", (int)user.Role);
            command.Parameters.AddWithValue("created_at", user.CreatedAt.ToUniversalTime());

            try
            {
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            catch (PostgresException exception) when
                (exception.SqlState == PostgresErrorCodes.UniqueViolation &&
                 exception.ConstraintName == "users_email_key")
            {
                throw new ValidationException(
                    DomainErrors.Messages.DuplicateEmail(user.Email),
                    DomainErrors.Codes.DuplicateEmail);
            }
        });
    }
}
