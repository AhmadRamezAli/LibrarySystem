namespace LibrarySystem.Domain.Enums;

public enum PdfErrorReason
{
    InvalidFormat = 0,
    FileTooLarge = 1,
    PasswordProtected = 2,
    NoExtractableText = 3,
    CorruptedFile = 4
}