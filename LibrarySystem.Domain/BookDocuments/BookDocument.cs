using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Enums;
using LibrarySystem.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.Domain.BookDocuments;

public sealed class BookDocument : IEntity<Guid>, IAggregateRoot, IHasCreation
{
    private const int MaxErrorMessageLength = 1000;

    public Guid BookId { get; private set; }
    public string FileName { get; private set; }
    public string FilePath { get; private set; }
    public int PageCount { get; private set; }
    public DocumentStatus Status { get; private set; }
    public string? ErrorMessage { get; private set; }
    public string? EmbeddingModel { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }

    public Guid Id { get;  set; }
    public DateTimeOffset CreatedAt { get; set; }

    public BookDocument(Guid bookId, string fileName, string filePath)
    {
        if (bookId == Guid.Empty)
        {
            throw new ArgumentException("Book ID cannot be empty.", nameof(bookId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        BookId = bookId;
        FileName = fileName.Trim();
        FilePath = filePath.Trim();
        PageCount = 0;
        Status = DocumentStatus.Pending;
        ErrorMessage = null;
        EmbeddingModel = null;
    }

    public BookDocument(
        Guid id,
        Guid bookId,
        string fileName,
        string filePath,
        int pageCount,
        DocumentStatus status,
        string? errorMessage,
        string? embeddingModel,
        DateTimeOffset uploadedAt)
        : this(bookId, fileName, filePath)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Document ID cannot be empty.", nameof(id));

        ArgumentOutOfRangeException.ThrowIfNegative(pageCount);

        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status));

        if (status == DocumentStatus.Indexed &&
            (pageCount == 0 || string.IsNullOrWhiteSpace(embeddingModel)))
            throw new ValidationException("An indexed document must have pages and an embedding model.");

        Id = id;
        PageCount = pageCount;
        Status = status;
        ErrorMessage = errorMessage;
        EmbeddingModel = embeddingModel;
        UploadedAt = uploadedAt;
    }

    public void MarkAsIndexed(int pageCount, string embeddingModel)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageCount);
        ArgumentException.ThrowIfNullOrWhiteSpace(embeddingModel);

        PageCount = pageCount;
        EmbeddingModel = embeddingModel.Trim();
        Status = DocumentStatus.Indexed;
        ErrorMessage = null;
    }

    public void MarkAsFailed(string errorMessage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);

        var trimmed = errorMessage.Trim();
        Status = DocumentStatus.Failed;
        ErrorMessage = trimmed.Length > MaxErrorMessageLength
            ? trimmed[..MaxErrorMessageLength]
            : trimmed;
    }
}
