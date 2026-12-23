using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.Domain.Users;

public sealed class User : IEntity<Guid>, IAggregateRoot, IHasCreation
{
    public Guid Id { get; private set; }
    public string FullName { get; private set; }
    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public UserRole Role { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    Guid IEntity<Guid>.Id { get => Id; set => Id = value; }
    DateTimeOffset IHasCreation.CreatedAt { get => CreatedAt; set => CreatedAt = value; }

    public bool IsAdmin => Role == UserRole.Admin;

    public User(
        string fullName,
        string email,
        string passwordHash,
        UserRole role = UserRole.Member)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role));

        FullName = fullName.Trim();
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        Role = role;
    }

    public User(
        Guid id,
        string fullName,
        string email,
        string passwordHash,
        UserRole role,
        DateTimeOffset createdAt)
        : this(fullName, email, passwordHash, role)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("User ID cannot be empty.", nameof(id));

        Id = id;
        CreatedAt = createdAt;
    }
}
