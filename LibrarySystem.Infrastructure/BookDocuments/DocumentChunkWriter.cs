using LibrarySystem.Domain.BookDocuments;
using LibrarySystem.Domain.Exceptions;
using LibrarySystem.Infrastructure.Persistence;
using Npgsql;
using NpgsqlTypes;
using Pgvector;

namespace LibrarySystem.Infrastructure.BookDocuments;

internal static class DocumentChunkWriter
{
    public static void Validate(Guid documentId, IReadOnlyList<DocumentChunk> chunks)
    {
        ArgumentNullException.ThrowIfNull(chunks);

        if (documentId == Guid.Empty)
            throw new ArgumentException("Document ID cannot be empty.", nameof(documentId));

        int dimensions = chunks.Count == 0 ? 0 : chunks[0].Embedding.Length;

        foreach (DocumentChunk chunk in chunks)
        {
            if (chunk.DocumentId != documentId)
                throw new ValidationException("All chunks must belong to the same document.");

            if (chunk.Embedding.Length != dimensions)
                throw new ValidationException("All chunks must have the same embedding dimensions.");

            EmbeddingValidation.Validate(chunk.Embedding);
        }
    }

    public static async Task LockDocumentAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id FROM book_documents WHERE id = @id FOR UPDATE;
            """;

        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("id", documentId);

        if (await command.ExecuteScalarAsync(cancellationToken) is null)
            throw new EntityNotFoundException(nameof(BookDocument), documentId);
    }

    public static async Task ReplaceAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid documentId,
        IReadOnlyList<DocumentChunk> chunks,
        CancellationToken cancellationToken)
    {
        const string deleteSql = "DELETE FROM document_chunks WHERE document_id = @id;";

        await using var delete = new NpgsqlCommand(deleteSql, connection, transaction);
        delete.Parameters.AddWithValue("id", documentId);
        await delete.ExecuteNonQueryAsync(cancellationToken);

        if (chunks.Count == 0)
            return;

        const string copySql = """
            COPY document_chunks (id, document_id, page_number, chunk_index, content, embedding)
            FROM STDIN (FORMAT BINARY)
            """;

        await using var writer = await connection.BeginBinaryImportAsync(copySql, cancellationToken);

        foreach (DocumentChunk chunk in chunks)
        {
            EntityInsertDefaults.Apply(chunk);

            await writer.StartRowAsync(cancellationToken);
            await writer.WriteAsync(chunk.Id, NpgsqlDbType.Uuid, cancellationToken);
            await writer.WriteAsync(chunk.DocumentId, NpgsqlDbType.Uuid, cancellationToken);
            await writer.WriteAsync(chunk.PageNumber, NpgsqlDbType.Integer, cancellationToken);
            await writer.WriteAsync(chunk.ChunkIndex, NpgsqlDbType.Integer, cancellationToken);
            await writer.WriteAsync(chunk.Content, NpgsqlDbType.Text, cancellationToken);
            await writer.WriteAsync(new Vector(chunk.Embedding), "vector", cancellationToken);
        }

        await writer.CompleteAsync(cancellationToken);
    }
}
