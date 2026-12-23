using LibrarySystem.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.Domain.Exceptions;


public static class DomainErrors
{
    public static class Codes
    {
        public const string EntityNotFound = "ENTITY_NOT_FOUND";
        public const string ValidationError = "VALIDATION_ERROR";
        public const string DuplicateEmail = "USER_DUPLICATE_EMAIL";
        public const string InvalidCredentials = "AUTH_INVALID_CREDENTIALS";
        public const string BookUnavailable = "BOOK_UNAVAILABLE";
        public const string DuplicateIsbn = "BOOK_DUPLICATE_ISBN";
        public const string BorrowingPolicyViolation = "BORROWING_POLICY_VIOLATION";
        public const string BorrowingAlreadyReturned = "BORROWING_ALREADY_RETURNED";
        public const string PdfInvalidFormat = "PDF_INVALID_FORMAT";
        public const string PdfFileTooLarge = "PDF_FILE_TOO_LARGE";
        public const string PdfPasswordProtected = "PDF_PASSWORD_PROTECTED";
        public const string PdfNoExtractableText = "PDF_NO_EXTRACTABLE_TEXT";
        public const string PdfCorruptedFile = "PDF_CORRUPTED_FILE";
        public const string AiProviderError = "AI_PROVIDER_ERROR";
        public const string DataAccessError = "DATA_ACCESS_ERROR";
    }

    public static class Messages
    {
        public static string EntityNotFound(string entityName, object key) =>
            $"{entityName} with identifier '{key}' was not found.";

        public static string DuplicateEmail(string email) =>
            $"A user with email '{email}' already exists.";

        public const string InvalidCredentials =
            "Invalid email or password.";

        public static string BookUnavailable(Guid bookId) =>
            $"Book '{bookId}' is currently checked out and unavailable.";

        public static string DuplicateIsbn(string isbn) =>
            $"A book with ISBN '{isbn}' already exists.";

        public static string MaxActiveLoansReached(int maxLoans) =>
            $"Borrowing limit reached. Users cannot hold more than {maxLoans} active loans at the same time.";

        public static string BorrowingAlreadyReturned(Guid borrowingId) =>
            $"Borrowing '{borrowingId}' has already been returned.";

        public static string PdfError(PdfErrorReason reason, int? maxFileSizeMb = null) => reason switch
        {
            PdfErrorReason.InvalidFormat => "The uploaded file is not a valid PDF document.",
            PdfErrorReason.FileTooLarge => maxFileSizeMb.HasValue
                ? $"The uploaded PDF exceeds the maximum allowed size of {maxFileSizeMb.Value} MB."
                : "The uploaded PDF exceeds the maximum allowed file size.",
            PdfErrorReason.PasswordProtected => "Password-protected PDF files are not supported.",
            PdfErrorReason.NoExtractableText => "This PDF appears to be scanned or contains no extractable text.",
            PdfErrorReason.CorruptedFile => "The PDF file is corrupted and could not be read.",
            _ => "Failed to process the uploaded PDF file."
        };

        public const string AiProviderUnavailable =
            "The AI service is temporarily unavailable. Please try again later.";

        public const string DataAccessFailure =
            "A database error occurred while processing your request.";
    }

    public static string GetPdfErrorCode(PdfErrorReason reason) => reason switch
    {
        PdfErrorReason.InvalidFormat => Codes.PdfInvalidFormat,
        PdfErrorReason.FileTooLarge => Codes.PdfFileTooLarge,
        PdfErrorReason.PasswordProtected => Codes.PdfPasswordProtected,
        PdfErrorReason.NoExtractableText => Codes.PdfNoExtractableText,
        PdfErrorReason.CorruptedFile => Codes.PdfCorruptedFile,
        _ => Codes.ValidationError
    };
}
