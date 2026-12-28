using CleanArch.Domain.Entities;
using CleanArch.Infrastructure.Persistence;
using CleanArch.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.UnitTests.Infrastructure.Persistence;

public class ProductRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ProductRepository _repository;

    public ProductRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        _context = new ApplicationDbContext(options);
        _context.Database.OpenConnection();
        _context.Database.EnsureCreated();
        _repository = new ProductRepository(_context);
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task GetAllAsync_ShouldReturnEveryPersistedProduct()
    {
        var products = new[]
        {
            new Product { Name = "Monitor", Price = 199.95m, Sku = "M1" },
            new Product { Name = "Cable", Price = 9.50m, Description = "HDMI" }
        };
        _context.Products.AddRange(products);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var result = await _repository.GetAllAsync();

        result.Should().BeEquivalentTo(products);
    }

    [Fact]
    public async Task UpdateAsync_ShouldPersistChangesToADetachedProduct()
    {
        var product = new Product { Name = "Mouse", Price = 15m, Sku = "M2" };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
        product.Name = "Wireless Mouse";
        product.Price = 24.99m;

        await _repository.UpdateAsync(product);

        var saved = await _context.Products.AsNoTracking().SingleAsync();
        saved.Should().BeEquivalentTo(product);
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveOnlyTheSelectedProduct()
    {
        var selected = new Product { Name = "Mouse", Price = 15m };
        var other = new Product { Name = "Keyboard", Price = 45m };
        _context.Products.AddRange(selected, other);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        await _repository.DeleteAsync(selected);

        var remaining = await _context.Products.AsNoTracking().SingleAsync();
        remaining.Should().BeEquivalentTo(other);
    }
}
