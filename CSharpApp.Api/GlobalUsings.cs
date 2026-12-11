// Global using directives

global using System.Collections.Concurrent;
global using System.Diagnostics;
global using System.Net.Http.Headers;
global using System.Threading.RateLimiting;
global using Asp.Versioning;
global using CSharpApp.Api.Configuration;
global using CSharpApp.Api.Endpoints;
global using CSharpApp.Api.Middleware;
global using CSharpApp.Application.Auth;
global using CSharpApp.Application.Categories;
global using CSharpApp.Application.Products;
global using CSharpApp.Infrastructure.Configuration;
global using Mediator;
global using Microsoft.AspNetCore.Diagnostics.HealthChecks;
global using Polly.CircuitBreaker;
global using Polly.Timeout;
global using Serilog;