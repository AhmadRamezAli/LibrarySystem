namespace LibrarySystem.Domain.Books;

public interface IBookRepository
{
    Task<IReadOnlyList<Book>> SearchAsync(
        string? title,
        string? author,
        string? isbn,
        CancellationToken cancellationToken = default);

    Task<Book?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Book book, CancellationToken cancellationToken = default);
}