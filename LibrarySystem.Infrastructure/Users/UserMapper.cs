using System.Data.Common;
using LibrarySystem.Domain.Enums;
using LibrarySystem.Domain.Users;

namespace LibrarySystem.Infrastructure.Users;

internal static class UserMapper
{
    public static User Map(DbDataReader reader)
    {
        return new User(
            reader.GetGuid(reader.GetOrdinal("id")),
            reader.GetString(reader.GetOrdinal("full_name")),
            reader.GetString(reader.GetOrdinal("email")),
            reader.GetString(reader.GetOrdinal("password_hash")),
            (UserRole)reader.GetInt32(reader.GetOrdinal("role")),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at")));
    }
}
