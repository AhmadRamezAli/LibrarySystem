using System.Data.Common;
using LibrarySystem.Domain.Borrowings;

namespace LibrarySystem.Infrastructure.Borrowings;

internal static class ActiveBorrowingMapper
{
    public static ActiveBorrowingRecord Map(DbDataReader reader)
    {
        return new ActiveBorrowingRecord(
            reader.GetGuid(reader.GetOrdinal("borrowing_id")),
            reader.GetGuid(reader.GetOrdinal("book_id")),
            reader.GetString(reader.GetOrdinal("isbn")),
            reader.GetString(reader.GetOrdinal("title")),
            reader.GetString(reader.GetOrdinal("author")),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at")),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("due_at")));
    }
}
