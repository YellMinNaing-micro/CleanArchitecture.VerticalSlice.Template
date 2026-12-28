using CleanArch.WebApi.Helpers;
using CleanArch.WebApi.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Http;

namespace CleanArch.UnitTests.WebApi.Helpers;

public class ApiResponseTests
{
    [Fact]
    public void ErrorResult_ForConflict_ShouldPreserveStatusRouteAndFieldErrors()
    {
        var message = new MessageResponse { EN = "Duplicate SKU", MM = "SKU တူနေပါသည်။" };
        var errors = new Dictionary<string, string[]> { ["Sku"] = ["Already in use"] };

        var result = ApiResponse.ErrorResult(StatusCodes.Status409Conflict, message, errors, "/api/products");

        result.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        result.Value.Should().BeEquivalentTo(new ApiResult(false, "/api/products", message, errors));
    }
}
