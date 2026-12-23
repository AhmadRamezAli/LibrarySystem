namespace LibrarySystem.Domain.Borrowings;

public interface IBorrowingRepository
{
    Task<IReadOnlyList<ActiveBorrowingRecord>> GetActiveByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    // Atomic transaction: decrements books.available_copies (WHERE > 0) and inserts borrowing
    Task BorrowAsync(Borrowing borrowing, CancellationToken cancellationToken = default);

    // Atomic transaction: sets borrowings.returned_at and increments books.available_copies
    // Returns false if no active borrowing matches borrowingId + userId
    Task<bool> ReturnAsync(
        Guid borrowingId,
        Guid userId,
        DateTimeOffset returnedAt,
        CancellationToken cancellationToken = default);
}

public sealed record ActiveBorrowingRecord(
    Guid BorrowingId,
    Guid BookId,
    string Isbn,
    string BookTitle,
    string Author,
    DateTimeOffset BorrowedAt,
    DateTimeOffset DueAt);