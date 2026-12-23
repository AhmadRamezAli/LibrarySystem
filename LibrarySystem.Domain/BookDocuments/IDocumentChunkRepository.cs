namespace LibrarySystem.Domain.BookDocuments;

public interface IDocumentChunkRepository
{
    // Stages a new chunk set and resets indexing status to Pending in one transaction.
    Task ReplaceForDocumentAsync(
        Guid documentId,
        IReadOnlyList<DocumentChunk> chunks,
        CancellationToken cancellationToken = default);

    // Cosine similarity across Indexed documents using the same model, optionally scoped to one book.
    Task<IReadOnlyList<ChunkSearchMatch>> SearchSimilarAsync(
        ReadOnlyMemory<float> queryEmbedding,
        string embeddingModel,
        int topK,
        double minRelevanceScore,
        Guid? bookId = null,
        CancellationToken cancellationToken = default);
}


public sealed record ChunkSearchMatch(
    Guid ChunkId,
    Guid DocumentId,
    Guid BookId,
    string BookTitle,
    string BookAuthor,
    int AvailableCopies,
    int PageNumber,
    string Content,
    double RelevanceScore)
{
    public bool IsBookAvailable => AvailableCopies > 0;
}
