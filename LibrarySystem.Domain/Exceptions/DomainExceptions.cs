using LibrarySystem.Domain.Enums;

namespace LibrarySystem.Domain.Exceptions;

public abstract class DomainException : Exception
{
    public string ErrorCode { get; }

    protected DomainException(string errorCode, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}

public sealed class EntityNotFoundException : DomainException
{
    public EntityNotFoundException(string entityName, object key)
        : base(DomainErrors.Codes.EntityNotFound, DomainErrors.Messages.EntityNotFound(entityName, key)) { }
}

public sealed class ValidationException : DomainException
{
    public ValidationException(string message, string errorCode = DomainErrors.Codes.ValidationError)
        : base(errorCode, message) { }
}

public sealed class AuthenticationException : DomainException
{
    public AuthenticationException(string message = DomainErrors.Messages.InvalidCredentials)
        : base(DomainErrors.Codes.InvalidCredentials, message) { }
}

public sealed class BookUnavailableException : DomainException
{
    public BookUnavailableException(Guid bookId)
        : base(DomainErrors.Codes.BookUnavailable, DomainErrors.Messages.BookUnavailable(bookId)) { }
}

public sealed class BorrowingPolicyException : DomainException
{
    public BorrowingPolicyException(string message, string errorCode = DomainErrors.Codes.BorrowingPolicyViolation)
        : base(errorCode, message) { }
}

public sealed class InvalidPdfException : DomainException
{
    public PdfErrorReason Reason { get; }

    public InvalidPdfException(
        PdfErrorReason reason,
        string? customMessage = null,
        Exception? innerException = null)
        : base(
            DomainErrors.GetPdfErrorCode(reason),
            customMessage ?? DomainErrors.Messages.PdfError(reason),
            innerException)
    {
        Reason = reason;
    }
}

public sealed class AiProviderException : DomainException
{
    public bool IsTransient { get; }

    public AiProviderException(
        string message = DomainErrors.Messages.AiProviderUnavailable,
        bool isTransient = true,
        Exception? innerException = null)
        : base(DomainErrors.Codes.AiProviderError, message, innerException)
    {
        IsTransient = isTransient;
    }
}

public sealed class DataAccessException : DomainException
{
    public DataAccessException(
        string message = DomainErrors.Messages.DataAccessFailure,
        Exception? innerException = null)
        : base(DomainErrors.Codes.DataAccessError, message, innerException) { }
}