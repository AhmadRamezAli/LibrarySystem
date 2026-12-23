using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.Domain.Books;

public sealed class Book : IEntity<Guid>, IAggregateRoot, IHasCreation
{
    public Guid Id { get; private set; }
    public string Isbn { get; private set; }
    public string Title { get; private set; }
    public string Author { get; private set; }
    public int? PublishedYear { get; private set; }
    public int TotalCopies { get; private set; }
    public int AvailableCopies { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    Guid IEntity<Guid>.Id { get => Id; set => Id = value; }
    DateTimeOffset IHasCreation.CreatedAt { get => CreatedAt; set => CreatedAt = value; }

    public bool IsAvailable => AvailableCopies > 0;
    public int BorrowedCopies => TotalCopies - AvailableCopies;

    public Book(
        string isbn,
        string title,
        string author,
        int totalCopies = 1,
        int? publishedYear = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(isbn);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(author);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(totalCopies);

        if (publishedYear.HasValue && (publishedYear < 1000 || publishedYear > DateTime.UtcNow.Year + 1))
        {
            throw new ValidationException("Published year is not valid.");
        }

        Isbn = isbn.Trim();
        Title = title.Trim();
        Author = author.Trim();
        TotalCopies = totalCopies;
        AvailableCopies = totalCopies;
        PublishedYear = publishedYear;
    }

    public Book(
        Guid id,
        string isbn,
        string title,
        string author,
        int totalCopies,
        int availableCopies,
        int? publishedYear,
        DateTimeOffset createdAt)
        : this(isbn, title, author, totalCopies, publishedYear)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Book ID cannot be empty.", nameof(id));

        if (availableCopies < 0 || availableCopies > totalCopies)
            throw new ValidationException("Available copies must be between zero and total copies.");

        Id = id;
        AvailableCopies = availableCopies;
        CreatedAt = createdAt;
    }

    public void MarkAsCheckedOut()
    {
        if (!IsAvailable)
        {
            throw new BookUnavailableException(Id);
        }

        AvailableCopies--;
    }

    public void MarkAsReturned()
    {
        if (AvailableCopies >= TotalCopies)
        {
            throw new ValidationException($"All copies of book '{Id}' are already marked as available.");
        }

        AvailableCopies++;
    }

    public void UpdateTotalCopies(int newTotalCopies)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(newTotalCopies);

        if (newTotalCopies < BorrowedCopies)
        {
            throw new ValidationException(
                $"Cannot reduce total copies to {newTotalCopies} while {BorrowedCopies} copy/copies are currently checked out.");
        }

        var delta = newTotalCopies - TotalCopies;
        TotalCopies = newTotalCopies;
        AvailableCopies += delta;
    }
}
