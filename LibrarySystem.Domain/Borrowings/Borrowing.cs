using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.Domain.Borrowings;


public sealed class Borrowing : IEntity<Guid>, IAggregateRoot, IHasCreation
{
    public Guid Id { get; private set; }
    public Guid BookId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset DueAt { get; private set; }
    public DateTimeOffset? ReturnedAt { get; private set; }

    Guid IEntity<Guid>.Id { get => Id; set => Id = value; }

    DateTimeOffset IHasCreation.CreatedAt
    {
        get => CreatedAt;
        set
        {
            if (DueAt <= value)
                throw new ValidationException("Due date must be after the borrow date.");

            if (ReturnedAt.HasValue && ReturnedAt.Value < value)
                throw new ValidationException("Return date cannot be earlier than the borrow date.");

            CreatedAt = value;
        }
    }

    public bool IsActive => ReturnedAt is null;

    public Borrowing(
        Guid bookId,
        Guid userId,
        DateTimeOffset dueAt,
        DateTimeOffset? createdAt = null)
    {
        if (bookId == Guid.Empty)
        {
            throw new ArgumentException("Book ID cannot be empty.", nameof(bookId));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));
        }

        var start = createdAt ?? DateTimeOffset.UtcNow;
        if (dueAt <= start)
        {
            throw new ValidationException("Due date must be after the borrow date.");
        }

        BookId = bookId;
        UserId = userId;
        CreatedAt = createdAt.GetValueOrDefault();
        DueAt = dueAt;
        ReturnedAt = null;
    }

    public void MarkReturned(DateTimeOffset returnedAt)
    {
        if (!IsActive)
        {
            throw new BorrowingPolicyException(
                DomainErrors.Messages.BorrowingAlreadyReturned(Id),
                DomainErrors.Codes.BorrowingAlreadyReturned);
        }

        if (returnedAt < CreatedAt)
        {
            throw new ValidationException("Return date cannot be earlier than the borrow date.");
        }

        ReturnedAt = returnedAt;
    }
}
