using LibrarySystem.Domain.BookDocuments;
using LibrarySystem.Domain.Enums;
using LibrarySystem.Infrastructure.Persistence;
using Npgsql;
using NpgsqlTypes;
using Pgvector;

namespace LibrarySystem.Infrastructure.BookDocuments;

internal sealed class DocumentChunkRepository(NpgsqlDataSource dataSource) : IDocumentChunkRepository
{
    public Task ReplaceForDocumentAsync(
        Guid documentId,
        IReadOnlyList<DocumentChunk> chunks,
        CancellationToken cancellationToken = default)
    {
        DocumentChunkWriter.Validate(documentId, chunks);

        return DatabaseOperation.ExecuteAsync(async () =>
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

            await DocumentChunkWriter.LockDocumentAsync(connection, transaction, documentId, cancellationToken);

            const string resetSql = """
                UPDATE book_documents
                SET status = @pending, page_count = 0, embedding_model = NULL, error_message = NULL
                WHERE id = @id;
                """;

            await using var reset = new NpgsqlCommand(resetSql, connection, transaction);
            reset.Parameters.AddWithValue("pending", (int)DocumentStatus.Pending);
            reset.Parameters.AddWithValue("id", documentId);
            await reset.ExecuteNonQueryAsync(cancellationToken);

            await DocumentChunkWriter.ReplaceAsync(connection, transaction, documentId, chunks, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        });
    }

    public Task<IReadOnlyList<ChunkSearchMatch>> SearchSimilarAsync(
        ReadOnlyMemory<float> queryEmbedding,
        string embeddingModel,
        int topK,
        double minRelevanceScore,
        Guid? bookId = null,
        CancellationToken cancellationToken = default)
    {
        EmbeddingValidation.Validate(queryEmbedding);
        ArgumentException.ThrowIfNullOrWhiteSpace(embeddingModel);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(topK);

        if (!double.IsFinite(minRelevanceScore) || minRelevanceScore < -1 || minRelevanceScore > 1)
            throw new ArgumentOutOfRangeException(nameof(minRelevanceScore));

        return DatabaseOperation.ExecuteAsync<IReadOnlyList<ChunkSearchMatch>>(async () =>
        {
            // Materialize the eligible set before comparing vectors so models with
            // different dimensions can safely coexist in the database.
            const string sql = """
                WITH eligible_chunks AS MATERIALIZED (
                    SELECT c.id AS chunk_id, d.id AS document_id, b.id AS book_id,
                           b.title, b.author, b.available_copies, c.page_number,
                           c.content, c.embedding
                    FROM document_chunks c
                    JOIN book_documents d ON d.id = c.document_id
                    JOIN books b ON b.id = d.book_id
                    WHERE d.status = @indexed_status
                      AND d.embedding_model = @embedding_model
                      AND (@book_id IS NULL OR b.id = @book_id)
                      AND vector_dims(c.embedding) = @dimensions
                )
                SELECT chunk_id, document_id, book_id, title, author, available_copies,
                       page_number, content, 1 - (embedding <=> @embedding) AS relevance_score
                FROM eligible_chunks
                WHERE (embedding <=> @embedding) <= (1 - @min_score)
                ORDER BY embedding <=> @embedding, chunk_id
                LIMIT @top_k;
                """;

            await using var command = dataSource.CreateCommand(sql);
            command.Parameters.AddWithValue("indexed_status", (int)DocumentStatus.Indexed);
            command.Parameters.AddWithValue("embedding_model", embeddingModel.Trim());
            command.Parameters.Add("book_id", NpgsqlDbType.Uuid).Value = (object?)bookId ?? DBNull.Value;
            command.Parameters.AddWithValue("dimensions", queryEmbedding.Length);
            command.Parameters.AddWithValue("embedding", new Vector(queryEmbedding));
            command.Parameters.AddWithValue("min_score", minRelevanceScore);
            command.Parameters.AddWithValue("top_k", topK);

            var matches = new List<ChunkSearchMatch>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
                matches.Add(ChunkSearchMatchMapper.Map(reader));

            return matches;
        });
    }
}
