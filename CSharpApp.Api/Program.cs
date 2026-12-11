var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog(logger => logger.ReadFrom.Configuration(builder.Configuration));

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddDefaultConfiguration(builder.Configuration);
builder.Services.AddHttpConfiguration();
builder.Services.AddProblemDetails();
// A failure of the upstream API is answered with 502, 503 or 504 instead of 500.
builder.Services.AddErrorHandlingConfiguration();
// A caller that sends too many requests is answered with 429 before the upstream API is called.
builder.Services.AddRateLimitingConfiguration();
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
// Unhandled exceptions become a ProblemDetails response instead of an empty one.
app.UseExceptionHandler();
// Responses without a body, such as 404, 401 and 429, get a ProblemDetails body too.
app.UseStatusCodePages();
// The limits are set per endpoint below: one for the API, a stricter one for login, none for the health checks.
app.UseRateLimiter();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

//app.UseHttpsRedirection();

// Every endpoint of the API is under api/v1. The endpoints themselves are in the Endpoints folder, one file per feature.
var api = app.NewVersionedApi().MapGroup("api/v{version:apiVersion}").HasApiVersion(1.0)
    .RequireRateLimiting(RateLimitingConfiguration.ApiPolicy);
api.MapProductsEndpoints();
api.MapCategoriesEndpoints();
api.MapAuthEndpoints();

// Self: the process answers. No checks run, so an upstream outage does not get a healthy instance restarted.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
// Self and the upstream API: the instance can actually serve requests.
app.MapHealthChecks("/health/ready");

app.Run();
