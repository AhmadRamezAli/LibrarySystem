using LibrarySystem.Domain.Common;

namespace LibrarySystem.Domain.BookDocuments;

public sealed class DocumentChunk : IEntity<Guid>
{
    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public int PageNumber { get; private set; }
    public int ChunkIndex { get; private set; }
    public string Content { get; private set; }
    public ReadOnlyMemory<float> Embedding { get; private set; }

    Guid IEntity<Guid>.Id { get => Id; set => Id = value; }

    public DocumentChunk(
        Guid documentId,
        int pageNumber,
        int chunkIndex,
        string content,
        ReadOnlyMemory<float> embedding)
    {
        if (documentId == Guid.Empty)
        {
            throw new ArgumentException("Document ID cannot be empty.", nameof(documentId));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageNumber);
        ArgumentOutOfRangeException.ThrowIfNegative(chunkIndex);
        ArgumentException.ThrowIfNullOrWhiteSpace(content);

        if (embedding.IsEmpty)
        {
            throw new ArgumentException("Embedding vector cannot be empty.", nameof(embedding));
        }

        DocumentId = documentId;
        PageNumber = pageNumber;
        ChunkIndex = chunkIndex;
        Content = content;
        Embedding = embedding;
    }
}
