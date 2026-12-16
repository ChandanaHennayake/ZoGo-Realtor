using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using zogo.API.Extensions;
using zogo.API.Middleware;
using zogo.Application.Exceptions;

namespace zogo.IntegrationTests;

/// <summary>
/// Verifies that clients only ever receive friendly messages and never
/// framework / database / network exception text.
/// </summary>
public class ErrorHandlingTests
{
    private static async Task<(int Status, JsonElement Body)> RunAsync(Exception toThrow)
    {
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw toThrow,
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        using var doc = await JsonDocument.ParseAsync(context.Response.Body);
        return (context.Response.StatusCode, doc.RootElement.Clone());
    }

    private static string Message(JsonElement body) => body.GetProperty("message").GetString()!;

    [Fact]
    public async Task UnknownException_Returns500_WithGenericMessage()
    {
        var (status, body) = await RunAsync(new NullReferenceException("Object reference not set to an instance of an object."));

        Assert.Equal(500, status);
        Assert.False(body.GetProperty("success").GetBoolean());
        Assert.DoesNotContain("Object reference", Message(body));
    }

    [Fact]
    public async Task DatabaseFailure_Returns503_FriendlyMessage()
    {
        var (status, body) = await RunAsync(new TimeoutException("Npgsql timeout while connecting to 10.0.0.5:6543"));

        Assert.Equal(503, status);
        Assert.Equal(ExceptionMessageExtensions.ServiceUnavailableMessage, Message(body));
    }

    [Fact]
    public async Task SaveFailure_ReturnsSaveFailedMessage()
    {
        var (status, body) = await RunAsync(new DbUpdateException("An error occurred while saving the entity changes."));

        Assert.Equal(500, status);
        Assert.Equal(ExceptionMessageExtensions.SaveFailedMessage, Message(body));
    }

    [Fact]
    public async Task NotFound_Returns404_WithReadableMessage()
    {
        var (status, body) = await RunAsync(new NotFoundException("PropertyMedia", Guid.NewGuid()));

        Assert.Equal(404, status);
        Assert.StartsWith("The requested property media could not be found", Message(body));
    }

    [Fact]
    public async Task Validation_Returns400_WithFieldErrors()
    {
        var (status, body) = await RunAsync(new ValidationException("Title", "Title is required."));

        Assert.Equal(400, status);
        Assert.Contains("Title is required.", body.GetProperty("errors").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public void BusinessRuleMessage_FromApplicationCode_IsShown()
    {
        Exception caught = null!;
        try
        {
            throw new InvalidOperationException("Offer amount must be greater than zero.");
        }
        catch (Exception ex)
        {
            caught = ex;
        }

        // Thrown from zogo.* code (this test assembly) => considered a business message.
        Assert.Equal("Offer amount must be greater than zero.", caught.ToUserMessage());
    }

    [Fact]
    public void FrameworkMessage_IsHidden()
    {
        Exception caught = null!;
        try
        {
            _ = new List<int>().First(); // throws from System.Linq
        }
        catch (Exception ex)
        {
            caught = ex;
        }

        Assert.Equal(ExceptionMessageExtensions.GenericMessage, caught.ToUserMessage());
    }
}
