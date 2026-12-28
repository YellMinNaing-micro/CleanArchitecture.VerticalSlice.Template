using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CleanArch.Application.Features.Products.Queries.GetProducts;
using CleanArch.WebApi.Models;
using FluentAssertions;

namespace CleanArch.IntegrationTests;

public sealed class DevelopmentWebApplicationFactory : CustomWebApplicationFactory
{
    protected override string EnvironmentName => "Development";
}

public class DevelopmentStartupTests(DevelopmentWebApplicationFactory factory)
    : IClassFixture<DevelopmentWebApplicationFactory>
{
    [Fact]
    public async Task Startup_ShouldCreateAndSeedProducts()
    {
        using var client = factory.CreateClient();

        var result = await client.GetFromJsonAsync<ApiResult<ProductDto[]>>("/api/products");

        result!.Success.Should().BeTrue();
        result.Data.Should().HaveCount(3).And.OnlyContain(p => p.Id > 0);
    }

    [Fact]
    public async Task OpenApi_ShouldDescribeProductOperations()
    {
        using var client = factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var paths = document.GetProperty("paths");
        var products = paths.EnumerateObject().Single(p =>
            p.Name.Equals("/api/products", StringComparison.OrdinalIgnoreCase));
        products.Value.EnumerateObject().Select(p => p.Name).Should().Contain(["get", "post"]);
    }

    [Fact]
    public async Task Root_ShouldRedirectToScalarReference()
    {
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });

        var response = await client.GetAsync("/");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().Be("/scalar/v1");
    }
}
