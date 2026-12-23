using LibrarySystem.Domain.BookDocuments;
using LibrarySystem.Domain.Books;
using LibrarySystem.Domain.Borrowings;
using LibrarySystem.Domain.Users;
using LibrarySystem.Infrastructure.BookDocuments;
using LibrarySystem.Infrastructure.Books;
using LibrarySystem.Infrastructure.Borrowings;
using LibrarySystem.Infrastructure.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pgvector;

namespace LibrarySystem.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString("LibraryDb");

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Connection string 'LibraryDb' is missing.");

        services.AddSingleton<NpgsqlDataSource>(_ =>
        {
            var builder = new NpgsqlDataSourceBuilder(connectionString);
            builder.UseVector();
            return builder.Build();
        });

        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IBorrowingRepository, BorrowingRepository>();
        services.AddScoped<IBookDocumentRepository, BookDocumentRepository>();
        services.AddScoped<IDocumentChunkRepository, DocumentChunkRepository>();

        return services;
    }
}
