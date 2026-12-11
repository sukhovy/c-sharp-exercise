# CSharpApp

An ASP.NET Core API on .NET 10 that serves data from <https://dummyjson.com>.

A solution to a take-home assignment, see [docs/ASSIGNMENT.md](docs/ASSIGNMENT.md).

## Run

Requires the .NET 10 SDK.

```
dotnet run --project CSharpApp.Api
```

Then open <http://localhost:5225/api/v1/getproducts>.

## Run in Docker

```
docker build -t csharpapp .
docker run --rm -p 8080:8080 -e RestApiSettings__Username=emilys -e RestApiSettings__Password=emilyspass csharpapp
```

Then open <http://localhost:8080/api/v1/getproducts>. The two variables are the upstream credentials that `/api/v1/me` needs; the other endpoints work without them.

## Test

```
dotnet test
```

## Design decisions

- **Named `HttpClient` from `IHttpClientFactory`.** The original service created its own `HttpClient` with `new` and kept it for the whole life of the application. The problems with that:
  - it set `BaseAddress` on each request, so every call after the first returned 500;
  - a client that is never recreated does not pick up DNS changes;
  - `HttpClientSettings` from `appsettings.json` (handler lifetime, retry count, delay) were never applied, so there were no retries;
  - the client could not be replaced in tests.
- **Settings through `IOptions`.** The original read them from a second service container built with `BuildServiceProvider()`.
- **Retries with `Microsoft.Extensions.Http.Resilience`.** It replaces `Microsoft.Extensions.Http.Polly`, which depends on a deprecated package. POST, PUT, PATCH and DELETE are not retried: repeating them could apply a change twice.
- **CQRS with MediatR 12.5.0.** See [ADR 0001](docs/adr/0001-use-mediatr-12.5.0.md).
- **New endpoints keep the original route naming.** See [ADR 0002](docs/adr/0002-keep-original-route-naming.md).
- **Built-in request validation of .NET 10.** See [ADR 0003](docs/adr/0003-built-in-request-validation.md).
- **JWT auth and `/api/v1/me`.** The application logs in to the upstream API itself with the configured credentials and uses the token to call the upstream `/auth/me`. The caller sends no token. Product and category requests go without it: those upstream endpoints are public.
  - The attached Postman and Insomnia collections send a Bearer token to our `/me`. It looks like a copy of the dummyjson `/auth/me` request (same name, same auth block) and contradicts the assignment text, which says to use the credentials from `appsettings.json`, so the header is ignored. How it could be used is described in [Security and performance concerns](#security-and-performance-concerns).
- **Cancellation.** The request's `CancellationToken` reaches the upstream call, so an aborted request stops it too.
- **Request logging and correlation.** Serilog request logging middleware writes one summary line per incoming request with its duration. All log lines written while handling a request carry the same `TraceId`, so they can be matched to each other and to the request.
- **Integration performance middleware.** `IntegrationPerformanceMiddleware` writes one log line per call to the upstream API (method, address, result and duration) and one line per request with the number of calls and their total time, all with the `TraceId` of the incoming request. It measures nothing by hand: `HttpClient` already reports every request it sends as an activity, the same data OpenTelemetry would export, and the middleware collects them. See [ADR 0004](docs/adr/0004-measure-upstream-calls-from-httpclient-activities.md).
- **Error handling.** Built from ready mechanisms, with no code of ours. `AddProblemDetails()` and `UseExceptionHandler()` turn an unhandled exception into a ProblemDetails response with status 500 and log it once with its stack trace. The `traceId` in the response is the id all log lines of that request carry: the retry attempts (Polly), every upstream call and their total (integration performance middleware) and the request summary (Serilog). What is not done is listed under future improvements.
- **Health checks.** `/health/live` reports the process itself and runs no checks, so an upstream outage does not get a healthy instance restarted. `/health/ready` also calls the upstream API, with a 5 second timeout.
- **Fixes in the original code.** Product images were always empty, each request wrote a log line per product, and the response was buffered into a string before parsing.

## Security and performance concerns

- **`/me` is open to anyone.** Not solved: this API has no authentication of its own. The attached collections already send a Bearer token to `/me`, and that is the way to improve the security of this API further: add a separate login endpoint, where the caller gets a token, and make `/me` answer 401 without a valid one.
- **The upstream password was stored in `appsettings.json`.** Solved: the credentials were moved to `appsettings.Development.json`, which is used for local runs only and is not published, so the published application and the Docker image contain no password. Outside Development the credentials come from the `RestApiSettings__Username` and `RestApiSettings__Password` environment variables. The assignment provides the credentials in `appsettings.json`; they are those of a public test user, so keeping them in the repository for local runs is acceptable, but a real secret would go to a secret store.
- **Every `/me` request logs in first.** Not solved. The log lines of the integration performance middleware show the cost: in our runs the login took about 210 ms of the 320 to 370 ms of a `/me` request. Solution: keep the token until shortly before it expires. `HybridCache` makes concurrent requests share one login, but the lifetime of an entry has to be set before the login and cannot be taken from the token the login returns. `IMemoryCache` allows that, but needs its own lock against concurrent logins. Possibly this should not be fixed at all: with the separate login endpoint from the first item the caller brings the token, the application no longer logs in for every `/me` request, and the problem goes away together with the security one.
- **`getproducts` returns every product in one response.** Not solved. The original endpoint asks the upstream API for all products (`limit=0`): today that is 194 products, about 300 KB read from the upstream API and 126 KB sent to the caller on every request, and both grow with the catalogue. `getproductsbycategory` works the same way. Solution to consider: paging. The upstream API already supports `limit` and `skip`, so the endpoints could accept them and pass them through, with a default page size. It changes what the original endpoint returns, so it needs a decision first: optional parameters that keep the current behaviour by default, or a new version of the API.

## Future improvements

- **More specific error responses.** Every failure of the upstream API becomes 500 now. Two ready mechanisms of ASP.NET Core would improve that:
  - `IExceptionHandler`: one class that maps a failed upstream call (`HttpRequestException`) to 502 Bad Gateway and a timeout to 504 Gateway Timeout, and leaves 500 for everything else.
  - `UseStatusCodePages()`: one line that gives responses without a body, such as 404 for an unknown product, a ProblemDetails body like the one 500 has. It does so because `AddProblemDetails()` is already registered; on its own it would answer with plain text.
- **Timeouts and a circuit breaker for upstream calls.** Today there are only retries. In our run with an unreachable upstream API a request took 12.5 seconds, three attempts of about 4 seconds each, before it failed. The package already in use, `Microsoft.Extensions.Http.Resilience`, has a ready standard handler, `AddStandardResilienceHandler()`, that adds a timeout per attempt, a total timeout and a circuit breaker. The rule not to retry POST, PUT, PATCH and DELETE has to be kept when switching to it.
- **Compression.** Nothing is compressed today, in either direction. Measured for the full product list: the upstream API sends 306 KB, and 46 KB when asked to compress it; our response to the caller is 126 KB. Both sides have a ready switch: automatic decompression on the `HttpClient` handler and the response compression middleware of ASP.NET Core.
- **Rate limiting.** Our API has none, and every request to it costs one or more upstream calls: two for `/me`, up to three when a call is retried. The upstream API limits requests itself (it reports `x-ratelimit-limit: 100` in its response headers), and all our callers share that one quota, so a single caller can use it up for everyone. ASP.NET Core has a ready rate limiting middleware (`AddRateLimiter()` and `UseRateLimiter()`) that answers 429 before the upstream API is called.
- **Metrics for memory, CPU and the thread pool.** Not exposed. .NET 10 already publishes them with no code of ours, for example `dotnet.process.memory.working_set`, `dotnet.process.cpu.time`, `dotnet.thread_pool.thread.count` and `dotnet.thread_pool.queue.length`, next to the durations of incoming and outgoing HTTP requests. They can be watched live with `dotnet-counters monitor --name CSharpApp.Api`. A `/metrics` endpoint takes OpenTelemetry, two packages and five lines in `Program.cs`. We tried it and did not add it: the package for that endpoint, `OpenTelemetry.Exporter.Prometheus.AspNetCore`, exists only as a beta version. The same metrics can go to Application Insights through the exporter from the next item.
- **OpenTelemetry with Application Insights.** Not implemented. The integration performance middleware only writes the `HttpClient` activities to the log. OpenTelemetry can export the same activities and the built-in duration metric with no custom code. Exported to Azure Monitor, they appear in Application Insights as dependencies with timings, next to the incoming request that caused them. It takes the `Azure.Monitor.OpenTelemetry.AspNetCore` package and one line in `Program.cs`, enabled only when a connection string is configured.

## AI usage

The work was done with Claude Code, an AI coding agent, under the rules in [CLAUDE.md](CLAUDE.md). I set those rules: the agent never commits, a change stays small enough to review, and the layers of Clean Architecture are kept.

**What the agent did.** It wrote the code, the tests and the drafts of the documentation, and ran the checks: builds, tests, the application against the live upstream API and the Docker image.

**What I did.** I set the scope, made the design decisions, reviewed every change and made every commit. Many of these decisions replaced what the agent had proposed or already written. Three examples out of many:

- **Integration performance middleware.** I rejected the agent's first solution, a `DelegatingHandler` with a stopwatch. Knowing that Application Insights collects dependency calls with no measuring code, I asked to read the data the platform already has ([ADR 0004](docs/adr/0004-measure-upstream-calls-from-httpclient-activities.md)).
- **Route naming.** The original naming is kept instead of the REST routes the agent started with ([ADR 0002](docs/adr/0002-keep-original-route-naming.md)).
- **Secrets.** The upstream password was moved out of the published configuration.

**Why an agent.** It speeds up the mechanical part and makes it cheap to check a claim by running it instead of assuming it. The judgment about what to build, what to leave out and what is good enough stayed with me.
