using CleanArch.Domain.Entities;
using CleanArch.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace CleanArch.UnitTests.Infrastructure.Persistence;

public class ApplicationDbContextInitializerTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ApplicationDbContextInitializer> _logger = Substitute.For<ILogger<ApplicationDbContextInitializer>>();
    private readonly ApplicationDbContextInitializer _initializer;

    public ApplicationDbContextInitializerTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        _context = new ApplicationDbContext(options);
        _context.Database.OpenConnection();
        _initializer = new ApplicationDbContextInitializer(_context, _logger);
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task InitialiseAsync_ShouldCreateAnEmptyProductsTable()
    {
        await _initializer.InitialiseAsync();

        (await _context.Products.AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task SeedAsync_WhenRepeated_ShouldPersistOneCopyOfEachSampleProduct()
    {
        await _initializer.InitialiseAsync();

        await _initializer.SeedAsync();
        await _initializer.SeedAsync();

        var products = await _context.Products.AsNoTracking().ToListAsync();
        products.Select(p => p.Sku).Should().BeEquivalentTo("APL-IP15P", "SAM-S24U", "SNY-WH1000XM5");
        products.Should().OnlyContain(p => p.Price > 0 && !string.IsNullOrWhiteSpace(p.Name));
    }

    [Fact]
    public async Task SeedAsync_WhenProductsExist_ShouldLeaveTheCatalogUnchanged()
    {
        await _initializer.InitialiseAsync();
        var existing = new Product { Name = "Keyboard", Price = 45m };
        _context.Products.Add(existing);
        await _context.SaveChangesAsync();

        await _initializer.SeedAsync();

        var products = await _context.Products.AsNoTracking().ToListAsync();
        products.Should().ContainSingle().Which.Should().BeEquivalentTo(existing);
    }

    [Fact]
    public async Task InitialiseAsync_WhenDatabaseIsReadOnly_ShouldLogAndRethrow()
    {
        await _context.Database.ExecuteSqlRawAsync("PRAGMA query_only = ON");

        var act = () => _initializer.InitialiseAsync();

        var failure = await act.Should().ThrowAsync<SqliteException>();
        AssertLoggedError(failure.Which, "initialising");
    }

    [Fact]
    public async Task SeedAsync_WhenSchemaIsMissing_ShouldLogAndRethrow()
    {
        var act = () => _initializer.SeedAsync();

        var failure = await act.Should().ThrowAsync<SqliteException>();
        AssertLoggedError(failure.Which, "seeding");
    }

    private void AssertLoggedError(Exception exception, string operation)
    {
        _logger.Received(1).Log(
            LogLevel.Error,
            Arg.Any<EventId>(),
            Arg.Is<Arg.AnyType>((object state) => state.ToString()!.Contains(operation)),
            exception,
            Arg.Any<Func<Arg.AnyType, Exception?, string>>());
    }
}
