using System.Data.Common;
using LibrarySystem.Domain.BookDocuments;
using LibrarySystem.Domain.Enums;

namespace LibrarySystem.Infrastructure.BookDocuments;

internal static class BookDocumentMapper
{
    public static BookDocument Map(DbDataReader reader)
    {
        int errorOrdinal = reader.GetOrdinal("error_message");
        int modelOrdinal = reader.GetOrdinal("embedding_model");

        return new BookDocument(
            reader.GetGuid(reader.GetOrdinal("id")),
            reader.GetGuid(reader.GetOrdinal("book_id")),
            reader.GetString(reader.GetOrdinal("file_name")),
            reader.GetString(reader.GetOrdinal("file_path")),
            reader.GetInt32(reader.GetOrdinal("page_count")),
            (DocumentStatus)reader.GetInt32(reader.GetOrdinal("status")),
            reader.IsDBNull(errorOrdinal) ? null : reader.GetString(errorOrdinal),
            reader.IsDBNull(modelOrdinal) ? null : reader.GetString(modelOrdinal),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("uploaded_at")));
    }
}
