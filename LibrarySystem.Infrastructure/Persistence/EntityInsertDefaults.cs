using LibrarySystem.Domain.Common;

namespace LibrarySystem.Infrastructure.Persistence;

internal static class EntityInsertDefaults
{
    public static void Apply(IEntity<Guid> entity)
    {
        if (entity is IHasCreation auditable && auditable.CreatedAt == default)
        {
            auditable.CreatedAt = DateTimeOffset.UtcNow;
        }

        if (entity.Id == Guid.Empty)
        {
            entity.Id = Guid.NewGuid();
        }
    }
}
