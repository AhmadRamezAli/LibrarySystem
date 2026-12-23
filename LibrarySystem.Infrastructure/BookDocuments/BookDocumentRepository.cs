using LibrarySystem.Domain.BookDocuments;
using LibrarySystem.Domain.Enums;
using LibrarySystem.Domain.Exceptions;
using LibrarySystem.Infrastructure.Persistence;
using Npgsql;
using NpgsqlTypes;

namespace LibrarySystem.Infrastructure.BookDocuments;

internal sealed class BookDocumentRepository(NpgsqlDataSource dataSource) : IBookDocumentRepository
{
    public Task<BookDocument?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return DatabaseOperation.ExecuteAsync<BookDocument?>(async () =>
        {
            const string sql = """
                SELECT id, book_id, file_name, file_path, page_count, status,
                       error_message, embedding_model, uploaded_at
                FROM book_documents WHERE id = @id;
                """;

            await using var command = dataSource.CreateCommand(sql);
            command.Parameters.AddWithValue("id", id);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken) ? BookDocumentMapper.Map(reader) : null;
        });
    }

    public Task<IReadOnlyList<BookDocument>> GetByBookIdAsync(
        Guid bookId,
        CancellationToken cancellationToken = default)
    {
        return DatabaseOperation.ExecuteAsync<IReadOnlyList<BookDocument>>(async () =>
        {
            const string sql = """
                SELECT id, book_id, file_name, file_path, page_count, status,
                       error_message, embedding_model, uploaded_at
                FROM book_documents
                WHERE book_id = @book_id
                ORDER BY uploaded_at DESC, id;
                """;

            await using var command = dataSource.CreateCommand(sql);
            command.Parameters.AddWithValue("book_id", bookId);

            var documents = new List<BookDocument>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
                documents.Add(BookDocumentMapper.Map(reader));

            return documents;
        });
    }

    public Task AddAsync(BookDocument document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (document.Status != DocumentStatus.Pending)
            throw new ValidationException("A new document must be pending before indexing.");

        EntityInsertDefaults.Apply(document);

        return DatabaseOperation.ExecuteAsync(async () =>
        {
            const string sql = """
                INSERT INTO book_documents (id, book_id, file_name, file_path, page_count,
                                            status, error_message, embedding_model, uploaded_at)
                VALUES (@id, @book_id, @file_name, @file_path, @page_count,
                        @status, @error_message, @embedding_model, @uploaded_at);
                """;

            await using var command = dataSource.CreateCommand(sql);
            AddStatusParameters(command, document);
            command.Parameters.AddWithValue("book_id", document.BookId);
            command.Parameters.AddWithValue("file_name", document.FileName);
            command.Parameters.AddWithValue("file_path", document.FilePath);
            command.Parameters.AddWithValue("uploaded_at", document.UploadedAt.ToUniversalTime());

            await command.ExecuteNonQueryAsync(cancellationToken);
        });
    }

    public Task UpdateStatusAsync(BookDocument document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);

        return DatabaseOperation.ExecuteAsync(async () =>
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

            await DocumentChunkWriter.LockDocumentAsync(connection, transaction, document.Id, cancellationToken);

            if (document.Status == DocumentStatus.Indexed)
            {
                const string sql = """
                    SELECT COALESCE(MAX(page_number), 0)
                    FROM document_chunks WHERE document_id = @id;
                    """;
                await using var check = new NpgsqlCommand(sql, connection, transaction);
                check.Parameters.AddWithValue("id", document.Id);

                if (await check.ExecuteScalarAsync(cancellationToken) is not int lastPage || lastPage == 0)
                    throw new ValidationException("An indexed document must have document chunks.");

                if (lastPage > document.PageCount)
                    throw new ValidationException("A chunk cannot refer to a page outside the document.");
            }

            await UpdateStatusAsync(connection, transaction, document, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    public Task CompleteIndexingAsync(
        BookDocument document,
        IReadOnlyList<DocumentChunk> chunks,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        DocumentChunkWriter.Validate(document.Id, chunks);

        if (document.Status != DocumentStatus.Indexed || chunks.Count == 0)
            throw new ValidationException("Indexing requires an indexed document and at least one chunk.");

        if (chunks.Any(chunk => chunk.PageNumber > document.PageCount))
            throw new ValidationException("A chunk cannot refer to a page outside the document.");

        return DatabaseOperation.ExecuteAsync(async () =>
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

            await DocumentChunkWriter.LockDocumentAsync(connection, transaction, document.Id, cancellationToken);
            await DocumentChunkWriter.ReplaceAsync(connection, transaction, document.Id, chunks, cancellationToken);
            await UpdateStatusAsync(connection, transaction, document, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        });
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return DatabaseOperation.ExecuteAsync(async () =>
        {
            const string sql = "DELETE FROM book_documents WHERE id = @id;";
            await using var command = dataSource.CreateCommand(sql);
            command.Parameters.AddWithValue("id", id);

            return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
        });
    }

    private static async Task UpdateStatusAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        BookDocument document,
        CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE book_documents
            SET page_count = @page_count, status = @status,
                error_message = @error_message, embedding_model = @embedding_model
            WHERE id = @id;
            """;

        await using var command = new NpgsqlCommand(sql, connection, transaction);
        AddStatusParameters(command, document);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddStatusParameters(NpgsqlCommand command, BookDocument document)
    {
        command.Parameters.AddWithValue("id", document.Id);
        command.Parameters.AddWithValue("page_count", document.PageCount);
        command.Parameters.AddWithValue("status", (int)document.Status);
        command.Parameters.Add("error_message", NpgsqlDbType.Text).Value =
            (object?)document.ErrorMessage ?? DBNull.Value;
        command.Parameters.Add("embedding_model", NpgsqlDbType.Text).Value =
            (object?)document.EmbeddingModel ?? DBNull.Value;
    }
}
