using LibrarySystem.Domain.Borrowings;
using LibrarySystem.Domain.Exceptions;
using LibrarySystem.Infrastructure.Persistence;
using Npgsql;

namespace LibrarySystem.Infrastructure.Borrowings;

internal sealed class BorrowingRepository(NpgsqlDataSource dataSource) : IBorrowingRepository
{
    public Task<IReadOnlyList<ActiveBorrowingRecord>> GetActiveByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return DatabaseOperation.ExecuteAsync<IReadOnlyList<ActiveBorrowingRecord>>(async () =>
        {
            const string sql = """
                SELECT r.id AS borrowing_id, r.book_id, b.isbn, b.title, b.author,
                       r.created_at, r.due_at
                FROM borrowings r
                JOIN books b ON b.id = r.book_id
                WHERE r.user_id = @user_id AND r.returned_at IS NULL
                ORDER BY r.created_at DESC, r.id;
                """;

            await using var command = dataSource.CreateCommand(sql);
            command.Parameters.AddWithValue("user_id", userId);

            var borrowings = new List<ActiveBorrowingRecord>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
                borrowings.Add(ActiveBorrowingMapper.Map(reader));

            return borrowings;
        });
    }

    public Task BorrowAsync(Borrowing borrowing, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(borrowing);

        if (!borrowing.IsActive)
            throw new ValidationException("Only active borrowings can be added.");

        return DatabaseOperation.ExecuteAsync(async () =>
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

            const string updateSql = """
                UPDATE books
                SET available_copies = available_copies - 1
                WHERE id = @book_id AND available_copies > 0;
                """;

            await using var update = new NpgsqlCommand(updateSql, connection, transaction);
            update.Parameters.AddWithValue("book_id", borrowing.BookId);

            if (await update.ExecuteNonQueryAsync(cancellationToken) == 0)
                throw new BookUnavailableException(borrowing.BookId);

            EntityInsertDefaults.Apply(borrowing);

            const string insertSql = """
                INSERT INTO borrowings (id, book_id, user_id, created_at, due_at)
                VALUES (@id, @book_id, @user_id, @created_at, @due_at);
                """;

            await using var insert = new NpgsqlCommand(insertSql, connection, transaction);
            insert.Parameters.AddWithValue("id", borrowing.Id);
            insert.Parameters.AddWithValue("book_id", borrowing.BookId);
            insert.Parameters.AddWithValue("user_id", borrowing.UserId);
            insert.Parameters.AddWithValue("created_at", borrowing.CreatedAt.ToUniversalTime());
            insert.Parameters.AddWithValue("due_at", borrowing.DueAt.ToUniversalTime());

            await insert.ExecuteNonQueryAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    public Task<bool> ReturnAsync(
        Guid borrowingId,
        Guid userId,
        DateTimeOffset returnedAt,
        CancellationToken cancellationToken = default)
    {
        return DatabaseOperation.ExecuteAsync(async () =>
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

            const string returnSql = """
                UPDATE borrowings
                SET returned_at = @returned_at
                WHERE id = @id AND user_id = @user_id AND returned_at IS NULL
                RETURNING book_id;
                """;

            await using var markReturned = new NpgsqlCommand(returnSql, connection, transaction);
            markReturned.Parameters.AddWithValue("id", borrowingId);
            markReturned.Parameters.AddWithValue("user_id", userId);
            markReturned.Parameters.AddWithValue("returned_at", returnedAt.ToUniversalTime());

            object? result;

            try
            {
                result = await markReturned.ExecuteScalarAsync(cancellationToken);
            }
            catch (PostgresException exception) when
                (exception.SqlState == PostgresErrorCodes.CheckViolation &&
                 exception.ConstraintName == "borrowings_return_date_check")
            {
                throw new ValidationException("Return date cannot be earlier than the borrow date.");
            }

            if (result is not Guid bookId)
                return false;

            const string restoreSql = """
                UPDATE books
                SET available_copies = available_copies + 1
                WHERE id = @book_id AND available_copies < total_copies;
                """;

            await using var restore = new NpgsqlCommand(restoreSql, connection, transaction);
            restore.Parameters.AddWithValue("book_id", bookId);

            if (await restore.ExecuteNonQueryAsync(cancellationToken) == 0)
                throw new ValidationException("The book's inventory does not allow this return.");

            await transaction.CommitAsync(cancellationToken);
            return true;
        });
    }
}
