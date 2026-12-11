var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog(logger => logger.ReadFrom.Configuration(builder.Configuration));

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddDefaultConfiguration(builder.Configuration);
builder.Services.AddHttpConfiguration();
builder.Services.AddProblemDetails();
// Built-in validation of minimal API parameters (.NET 10): an invalid request is answered with 400 and the errors per field.
builder.Services.AddValidation();
// In Development a request that cannot be bound throws by default and would end up as 500. Keep it 400 everywhere.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
// The version is part of the route (api/v{version}), so read it from the URL segment only.
builder.Services.AddApiVersioning(options => options.ApiVersionReader = new UrlSegmentApiVersionReader());

var app = builder.Build();

// One summary line per incoming request. It shares its TraceId with every log line written while handling it.
app.UseSerilogRequestLogging();
// One line per call to the upstream API with its duration, and their number and total time per request. Placed before the exception handler, so the total of a failed request is logged too.
app.UseMiddleware<IntegrationPerformanceMiddleware>();
// Unhandled exceptions become a ProblemDetails response instead of an empty 500.
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

//app.UseHttpsRedirection();

var versionedEndpointRouteBuilder = app.NewVersionedApi();

versionedEndpointRouteBuilder.MapGet("api/v{version:apiVersion}/getproducts", async (ISender sender, CancellationToken cancellationToken) =>
    {
        var products = await sender.Send(new GetProductsQuery(), cancellationToken);
        return products;
    })
    .WithName("GetProducts")
    .HasApiVersion(1.0);

versionedEndpointRouteBuilder.MapGet("api/v{version:apiVersion}/getproduct/{id}", async (int id, ISender sender, CancellationToken cancellationToken) =>
    {
        var product = await sender.Send(new GetProductQuery(id), cancellationToken);
        return product is null ? Results.NotFound() : Results.Ok(product);
    })
    .WithName("GetProduct")
    .HasApiVersion(1.0);

versionedEndpointRouteBuilder.MapPost("api/v{version:apiVersion}/createproduct", async (CreateProductCommand command, ISender sender, CancellationToken cancellationToken) =>
    {
        var product = await sender.Send(command, cancellationToken);
        // No Location header: the upstream API only simulates the write, so the new product cannot be read back.
        return Results.Created((string?)null, product);
    })
    .WithName("CreateProduct")
    .HasApiVersion(1.0);

versionedEndpointRouteBuilder.MapGet("api/v{version:apiVersion}/getcategories", async (ISender sender, CancellationToken cancellationToken) =>
    {
        var categories = await sender.Send(new GetCategoriesQuery(), cancellationToken);
        return categories;
    })
    .WithName("GetCategories")
    .HasApiVersion(1.0);

versionedEndpointRouteBuilder.MapGet("api/v{version:apiVersion}/getcategorylist", async (ISender sender, CancellationToken cancellationToken) =>
    {
        var names = await sender.Send(new GetCategoryListQuery(), cancellationToken);
        return names;
    })
    .WithName("GetCategoryList")
    .HasApiVersion(1.0);

versionedEndpointRouteBuilder.MapGet("api/v{version:apiVersion}/getproductsbycategory/{slug}", async (string slug, ISender sender, CancellationToken cancellationToken) =>
    {
        var products = await sender.Send(new GetProductsByCategoryQuery(slug), cancellationToken);
        return products;
    })
    .WithName("GetProductsByCategory")
    .HasApiVersion(1.0);

// The caller's credentials go to the upstream API, which checks them and issues the token.
versionedEndpointRouteBuilder.MapPost("api/v{version:apiVersion}/login", async (LoginCommand command, ISender sender, CancellationToken cancellationToken) =>
    {
        var login = await sender.Send(command, cancellationToken);
        return login is null ? Results.Unauthorized() : Results.Ok(login);
    })
    .WithName("Login")
    .HasApiVersion(1.0);

// The profile of the caller. The caller proves who they are with the token from the login above.
versionedEndpointRouteBuilder.MapGet("api/v{version:apiVersion}/me", async (HttpRequest request, ISender sender, CancellationToken cancellationToken) =>
    {
        // No Bearer token: 401 without calling the upstream API.
        if (!AuthenticationHeaderValue.TryParse(request.Headers.Authorization, out var authorization)
            || !"Bearer".Equals(authorization.Scheme, StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(authorization.Parameter))
        {
            return Results.Unauthorized();
        }

        var profile = await sender.Send(new GetProfileQuery(authorization.Parameter), cancellationToken);
        // No profile: the upstream API did not accept the token, it is invalid or expired.
        return profile is null ? Results.Unauthorized() : Results.Ok(profile);
    })
    .WithName("GetProfile")
    .HasApiVersion(1.0);

// Self: the process answers. No checks run, so an upstream outage does not get a healthy instance restarted.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
// Self and the upstream API: the instance can actually serve requests.
app.MapHealthChecks("/health/ready");

app.Run();