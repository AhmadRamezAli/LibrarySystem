using LibrarySystem.Domain.Books;
using LibrarySystem.Domain.Exceptions;
using LibrarySystem.Infrastructure.Persistence;
using Npgsql;
using NpgsqlTypes;

namespace LibrarySystem.Infrastructure.Books;

internal sealed class BookRepository(NpgsqlDataSource dataSource) : IBookRepository
{
    public Task<IReadOnlyList<Book>> SearchAsync(
        string? title,
        string? author,
        string? isbn,
        CancellationToken cancellationToken = default)
    {
        return DatabaseOperation.ExecuteAsync<IReadOnlyList<Book>>(async () =>
        {
            const string sql = """
                SELECT id, isbn, title, author, published_year,
                       total_copies, available_copies, created_at
                FROM books
                WHERE (@title IS NULL OR strpos(lower(title), lower(@title)) > 0)
                  AND (@author IS NULL OR strpos(lower(author), lower(@author)) > 0)
                  AND (@isbn IS NULL OR isbn = @isbn)
                ORDER BY title, id;
                """;

            await using var command = dataSource.CreateCommand(sql);
            command.Parameters.Add("title", NpgsqlDbType.Text).Value = NormalizeSearch(title);
            command.Parameters.Add("author", NpgsqlDbType.Text).Value = NormalizeSearch(author);
            command.Parameters.Add("isbn", NpgsqlDbType.Text).Value = NormalizeSearch(isbn);

            var books = new List<Book>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
                books.Add(BookMapper.Map(reader));

            return books;
        });
    }

    public Task<Book?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return DatabaseOperation.ExecuteAsync<Book?>(async () =>
        {
            const string sql = """
                SELECT id, isbn, title, author, published_year,
                       total_copies, available_copies, created_at
                FROM books
                WHERE id = @id;
                """;

            await using var command = dataSource.CreateCommand(sql);
            command.Parameters.AddWithValue("id", id);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken) ? BookMapper.Map(reader) : null;
        });
    }

    public Task AddAsync(Book book, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(book);
        EntityInsertDefaults.Apply(book);

        return DatabaseOperation.ExecuteAsync(async () =>
        {
            const string sql = """
                INSERT INTO books (id, isbn, title, author, published_year,
                                   total_copies, available_copies, created_at)
                VALUES (@id, @isbn, @title, @author, @published_year,
                        @total_copies, @available_copies, @created_at);
                """;

            await using var command = dataSource.CreateCommand(sql);
            command.Parameters.AddWithValue("id", book.Id);
            command.Parameters.AddWithValue("isbn", book.Isbn);
            command.Parameters.AddWithValue("title", book.Title);
            command.Parameters.AddWithValue("author", book.Author);
            command.Parameters.Add("published_year", NpgsqlDbType.Integer).Value =
                (object?)book.PublishedYear ?? DBNull.Value;
            command.Parameters.AddWithValue("total_copies", book.TotalCopies);
            command.Parameters.AddWithValue("available_copies", book.AvailableCopies);
            command.Parameters.AddWithValue("created_at", book.CreatedAt.ToUniversalTime());

            try
            {
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            catch (PostgresException exception) when
                (exception.SqlState == PostgresErrorCodes.UniqueViolation &&
                 exception.ConstraintName == "books_isbn_key")
            {
                throw new ValidationException(
                    DomainErrors.Messages.DuplicateIsbn(book.Isbn),
                    DomainErrors.Codes.DuplicateIsbn);
            }
        });
    }

    private static object NormalizeSearch(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim();
    }
}
