using FluentValidation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using zogo.API.Filters;
using zogo.Application.Common;
using zogo.Application.DTOs.Admin;
using zogo.Application.Validators.Admin;

namespace zogo.IntegrationTests;

public class FilterTests
{
    private static ActionContext Context(IServiceProvider services) =>
        new(new DefaultHttpContext { RequestServices = services }, new RouteData(), new ActionDescriptor());

    [Fact]
    public async Task ValidationFilter_returns_400_with_readable_errors_and_skips_action()
    {
        var services = new ServiceCollection()
            .AddSingleton<IValidator<UpsertSimpleMasterRequest>, UpsertSimpleMasterRequestValidator>()
            .BuildServiceProvider();
        var context = new ActionExecutingContext(Context(services), new List<IFilterMetadata>(),
            new Dictionary<string, object?> { ["request"] = new UpsertSimpleMasterRequest { Code = "bad code", Name = "" } }, controller: null!);

        var actionRan = false;
        await new ValidationFilter().OnActionExecutionAsync(context, () => { actionRan = true; return Task.FromResult<ActionExecutedContext>(null!); });

        Assert.False(actionRan);
        var result = Assert.IsType<BadRequestObjectResult>(context.Result);
        var body = Assert.IsType<ApiResponse>(result.Value);
        Assert.Contains("Name is required.", body.Errors!);
        Assert.Contains(body.Errors!, e => e.StartsWith("Code can only contain"));
    }

    [Fact]
    public async Task ValidationFilter_lets_valid_requests_through()
    {
        var services = new ServiceCollection()
            .AddSingleton<IValidator<UpsertSimpleMasterRequest>, UpsertSimpleMasterRequestValidator>()
            .BuildServiceProvider();
        var context = new ActionExecutingContext(Context(services), new List<IFilterMetadata>(),
            new Dictionary<string, object?> { ["request"] = new UpsertSimpleMasterRequest { Code = "HOUSE", Name = "House" }, ["id"] = (short)3 }, controller: null!);

        var actionRan = false;
        await new ValidationFilter().OnActionExecutionAsync(context, () => { actionRan = true; return Task.FromResult<ActionExecutedContext>(null!); });

        Assert.True(actionRan);
        Assert.Null(context.Result);
    }

    [Theory]
    [InlineData("Production", false, true)]
    [InlineData("Production", true, false)]
    [InlineData("Development", false, false)]
    public void DevelopmentOnly_hides_test_endpoints_in_production(string environment, bool flag, bool blocked)
    {
        var services = new ServiceCollection()
            .AddSingleton<IWebHostEnvironment>(new FakeEnv { EnvironmentName = environment })
            .AddSingleton<IConfiguration>(new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["EnableTestEndpoints"] = flag.ToString() }).Build())
            .BuildServiceProvider();
        var context = new ResourceExecutingContext(Context(services), new List<IFilterMetadata>(), new List<IValueProviderFactory>());

        new DevelopmentOnlyAttribute().OnResourceExecuting(context);

        if (blocked) Assert.IsType<NotFoundObjectResult>(context.Result);
        else Assert.Null(context.Result);
    }

    private sealed class FakeEnv : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Production";
        public string ApplicationName { get; set; } = "zogo";
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
