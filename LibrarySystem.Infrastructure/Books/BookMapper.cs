using System.Data.Common;
using LibrarySystem.Domain.Books;

namespace LibrarySystem.Infrastructure.Books;

internal static class BookMapper
{
    public static Book Map(DbDataReader reader)
    {
        int publishedYearOrdinal = reader.GetOrdinal("published_year");

        return new Book(
            reader.GetGuid(reader.GetOrdinal("id")),
            reader.GetString(reader.GetOrdinal("isbn")),
            reader.GetString(reader.GetOrdinal("title")),
            reader.GetString(reader.GetOrdinal("author")),
            reader.GetInt32(reader.GetOrdinal("total_copies")),
            reader.GetInt32(reader.GetOrdinal("available_copies")),
            reader.IsDBNull(publishedYearOrdinal) ? null : reader.GetInt32(publishedYearOrdinal),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at")));
    }
}
