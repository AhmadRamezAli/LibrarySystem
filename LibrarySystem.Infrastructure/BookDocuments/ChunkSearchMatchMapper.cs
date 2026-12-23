using System.Data.Common;
using LibrarySystem.Domain.BookDocuments;

namespace LibrarySystem.Infrastructure.BookDocuments;

internal static class ChunkSearchMatchMapper
{
    public static ChunkSearchMatch Map(DbDataReader reader)
    {
        return new ChunkSearchMatch(
            reader.GetGuid(reader.GetOrdinal("chunk_id")),
            reader.GetGuid(reader.GetOrdinal("document_id")),
            reader.GetGuid(reader.GetOrdinal("book_id")),
            reader.GetString(reader.GetOrdinal("title")),
            reader.GetString(reader.GetOrdinal("author")),
            reader.GetInt32(reader.GetOrdinal("available_copies")),
            reader.GetInt32(reader.GetOrdinal("page_number")),
            reader.GetString(reader.GetOrdinal("content")),
            reader.GetDouble(reader.GetOrdinal("relevance_score")));
    }
}
