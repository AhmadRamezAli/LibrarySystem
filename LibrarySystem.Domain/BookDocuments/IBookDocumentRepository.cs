namespace LibrarySystem.Domain.BookDocuments;

public interface IBookDocumentRepository
{
    Task<BookDocument?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookDocument>> GetByBookIdAsync(Guid bookId, CancellationToken cancellationToken = default);
    Task AddAsync(BookDocument document, CancellationToken cancellationToken = default);
    Task UpdateStatusAsync(BookDocument document, CancellationToken cancellationToken = default);

    // Atomically replaces chunks and publishes the indexed document metadata.
    Task CompleteIndexingAsync(
        BookDocument document,
        IReadOnlyList<DocumentChunk> chunks,
        CancellationToken cancellationToken = default);

    // Relies on PostgreSQL ON DELETE CASCADE to remove all associated document_chunks
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
