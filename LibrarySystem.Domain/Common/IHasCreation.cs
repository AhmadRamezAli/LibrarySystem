namespace LibrarySystem.Domain.Common;

public interface IHasCreation
{
    DateTimeOffset CreatedAt { get; set; }
}
