# CSharpApp

An ASP.NET Core API on .NET 10 that serves data from <https://dummyjson.com>.

A solution to a take-home assignment, see [docs/ASSIGNMENT.md](docs/ASSIGNMENT.md).

## Run

Requires the .NET 10 SDK.

```
dotnet run --project CSharpApp.Api
```

Then open <http://localhost:5225/api/v1/getproducts>.

`/api/v1/me` requires a token. Log in with the credentials of dummyjson's public test user and send the `accessToken` from the answer as a Bearer token:

```
curl -X POST http://localhost:5225/api/v1/login -H "Content-Type: application/json" -d "{\"username\":\"emilys\",\"password\":\"emilyspass\"}"
curl http://localhost:5225/api/v1/me -H "Authorization: Bearer <accessToken>"
```

## Run in Docker

```
docker build -t csharpapp .
docker run --rm -p 8080:8080 csharpapp
```

Then open <http://localhost:8080/api/v1/getproducts>.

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
- **CQRS with Mediator.** The solution started on MediatR, pinned to 12.5.0, the last version before its license changed. It then moved to Mediator, a library with the same interfaces, an MIT license and handler lookup generated at build time. See [ADR 0006](docs/adr/0006-replace-mediatr-with-mediator.md), which replaces [ADR 0001](docs/adr/0001-use-mediatr-12.5.0.md).
- **New endpoints keep the original route naming.** See [ADR 0002](docs/adr/0002-keep-original-route-naming.md).
- **Built-in request validation of .NET 10.** See [ADR 0003](docs/adr/0003-built-in-request-validation.md).
- **JWT auth: the caller logs in, and `/api/v1/me` requires the token.** `POST /api/v1/login` passes the caller's username and password to the upstream API and returns the access token. `GET /api/v1/me` requires that token as `Authorization: Bearer`, passes it to the upstream `/auth/me` and returns the profile. Without a token, or with one the upstream API does not accept, the answer is 401. The application stores no credentials. Product and category requests go without a token: those upstream endpoints are public. See [ADR 0005](docs/adr/0005-caller-logs-in-and-me-requires-the-token.md).
  - **This is my decision, and it departs from one sentence of the assignment**, which says to use the credentials from `appsettings.json`. The first version did exactly that: the application logged in itself and returned the profile to anyone who asked. I replaced it, because without this change the application has no security of its own at all: `/me` is open to everyone, a password sits in the configuration, and JWT protects nothing a caller can see. The credentials are still the ones the assignment provides, those of dummyjson's public test user. The caller sends them now.
  - The attached Postman and Insomnia collections work unchanged: they already send a Bearer token to our `/me`, the one their login request to dummyjson returns. A token from dummyjson directly and one from our `/login` are the same kind of token, and `/me` accepts both.
- **Cancellation.** The request's `CancellationToken` reaches the upstream call, so an aborted request stops it too.
- **Request logging and correlation.** Serilog request logging middleware writes one summary line per incoming request with its duration. All log lines written while handling a request carry the same `TraceId`, so they can be matched to each other and to the request.
- **Integration performance middleware.** `IntegrationPerformanceMiddleware` writes one log line per call to the upstream API (method, address, result and duration) and one line per request with the number of calls and their total time, all with the `TraceId` of the incoming request. It measures nothing by hand: `HttpClient` already reports every request it sends as an activity, the same data OpenTelemetry would export, and the middleware collects them. See [ADR 0004](docs/adr/0004-measure-upstream-calls-from-httpclient-activities.md).
- **Error handling.** Built from ready mechanisms, with no code of ours. `AddProblemDetails()` and `UseExceptionHandler()` turn an unhandled exception into a ProblemDetails response with status 500 and log it once with its stack trace. The `traceId` in the response is the id all log lines of that request carry: the retry attempts (Polly), every upstream call and their total (integration performance middleware) and the request summary (Serilog). What is not done is listed under future improvements.
- **Health checks.** `/health/live` reports the process itself and runs no checks, so an upstream outage does not get a healthy instance restarted. `/health/ready` also calls the upstream API, with a 5 second timeout.
- **Fixes in the original code.** Product images were always empty, each request wrote a log line per product, and the response was buffered into a string before parsing.

## Security and performance concerns

- **`/me` was open to anyone.** Solved: it requires a Bearer token, which the caller gets from `/login`. Without a token the answer is 401 and the upstream API is not called. See the JWT item above and [ADR 0005](docs/adr/0005-caller-logs-in-and-me-requires-the-token.md).
- **The upstream password was stored in the configuration.** Solved by the same change: the application stores no credentials at all, so neither the repository's configuration files nor the Docker image contain a password, and none has to be passed in at start.
- **Every `/me` request logged in first.** Solved by the same change: the caller brings the token, so a `/me` request makes one upstream call instead of two. The log lines of the integration performance middleware showed the cost: in our runs the login took about 210 ms of the 320 to 370 ms of a `/me` request. The one call that is left takes about 50 ms.
- **Nothing limits login attempts or requests with a made-up token.** Not solved. Only the upstream API can check a password or a token: its tokens are signed with a secret that only dummyjson has (HS256), so our application cannot check them itself, and every attempt costs an upstream call. Solution: rate limiting, stricter for `/login`; see [Future improvements](#future-improvements).
- **Passwords and tokens pass through this API.** Neither is written to the logs: the request logging writes no headers and no bodies. But the application itself listens on plain HTTP, also in Docker (port 8080). Not solved in the application, because the right solution belongs to the deployment: do not listen on HTTP for callers at all. A proxy or an ingress in front holds the certificate and opens only the HTTPS port, and the application's HTTP port stays internal. A caller that uses `http://` by mistake then cannot connect, so it sends nothing.
  - The original code has `app.UseHttpsRedirection()` commented out. We tried enabling it and left it as it was. A redirect answers a request that has already been sent: the password or token in it has already travelled unencrypted, and the caller keeps working without noticing. In a default run and in Docker, where there is no HTTPS port, it did nothing but log a warning.
- **`getproducts` returns every product in one response.** Not solved. The original endpoint asks the upstream API for all products (`limit=0`): today that is 194 products, about 300 KB read from the upstream API and 126 KB sent to the caller on every request, and both grow with the catalogue. `getproductsbycategory` works the same way. Solution to consider: paging. The upstream API already supports `limit` and `skip`, so the endpoints could accept them and pass them through, with a default page size. It changes what the original endpoint returns, so it needs a decision first: optional parameters that keep the current behaviour by default, or a new version of the API.

## Future improvements

- **More specific error responses.** Every failure of the upstream API becomes 500 now. Two ready mechanisms of ASP.NET Core would improve that:
  - `IExceptionHandler`: one class that maps a failed upstream call (`HttpRequestException`) to 502 Bad Gateway and a timeout to 504 Gateway Timeout, and leaves 500 for everything else.
  - `UseStatusCodePages()`: one line that gives responses without a body, such as 404 for an unknown product, a ProblemDetails body like the one 500 has. It does so because `AddProblemDetails()` is already registered; on its own it would answer with plain text.
- **Timeouts and a circuit breaker for upstream calls.** Today there are only retries. In our run with an unreachable upstream API a request took 12.5 seconds, three attempts of about 4 seconds each, before it failed. The package already in use, `Microsoft.Extensions.Http.Resilience`, has a ready standard handler, `AddStandardResilienceHandler()`, that adds a timeout per attempt, a total timeout and a circuit breaker. The rule not to retry POST, PUT, PATCH and DELETE has to be kept when switching to it.
- **Compression.** Nothing is compressed today, in either direction. Measured for the full product list: the upstream API sends 306 KB, and 46 KB when asked to compress it; our response to the caller is 126 KB. Both sides have a ready switch: automatic decompression on the `HttpClient` handler and the response compression middleware of ASP.NET Core.
- **Rate limiting.** Our API has none, and every request to it costs an upstream call, up to three when it is retried. `/login` and `/me` need a limit most: today nothing stops password guessing or a stream of requests with made-up tokens. The upstream API limits requests itself (it reports `x-ratelimit-limit: 100` in its response headers), and all our callers share that one quota, so a single caller can use it up for everyone. ASP.NET Core has a ready rate limiting middleware (`AddRateLimiter()` and `UseRateLimiter()`) that answers 429 before the upstream API is called.
- **Metrics for memory, CPU and the thread pool.** Not exposed. .NET 10 already publishes them with no code of ours, for example `dotnet.process.memory.working_set`, `dotnet.process.cpu.time`, `dotnet.thread_pool.thread.count` and `dotnet.thread_pool.queue.length`, next to the durations of incoming and outgoing HTTP requests. They can be watched live with `dotnet-counters monitor --name CSharpApp.Api`. A `/metrics` endpoint takes OpenTelemetry, two packages and five lines in `Program.cs`. We tried it and did not add it: the package for that endpoint, `OpenTelemetry.Exporter.Prometheus.AspNetCore`, exists only as a beta version. The same metrics can go to Application Insights through the exporter from the next item.
- **OpenTelemetry with Application Insights.** Not implemented. The integration performance middleware only writes the `HttpClient` activities to the log. OpenTelemetry can export the same activities and the built-in duration metric with no custom code. Exported to Azure Monitor, they appear in Application Insights as dependencies with timings, next to the incoming request that caused them. It takes the `Azure.Monitor.OpenTelemetry.AspNetCore` package and one line in `Program.cs`, enabled only when a connection string is configured.

## AI usage

The work was done with Claude Code, an AI coding agent, under the rules in [CLAUDE.md](CLAUDE.md). I set those rules: the agent never commits, a change stays small enough to review, and the layers of Clean Architecture are kept.

**What the agent did.** It wrote the code, the tests and the drafts of the documentation, and ran the checks: builds, tests, the application against the live upstream API and the Docker image.

**What I did.** I set the scope, made the design decisions, reviewed every change and made every commit. Many of these decisions replaced what the agent had proposed or already written. Three examples out of many:

- **Integration performance middleware.** I rejected the agent's first solution, a `DelegatingHandler` with a stopwatch. Knowing that Application Insights collects dependency calls with no measuring code, I asked to read the data the platform already has ([ADR 0004](docs/adr/0004-measure-upstream-calls-from-httpclient-activities.md)).
- **Route naming.** The original naming is kept instead of the REST routes the agent started with ([ADR 0002](docs/adr/0002-keep-original-route-naming.md)).
- **Authentication.** The first version followed the assignment text literally: the application logged in with credentials from its configuration, and `/me` answered anyone. I decided to replace it with a login endpoint and a `/me` that requires the caller's token, although that departs from the text: without it the application had no security of its own ([ADR 0005](docs/adr/0005-caller-logs-in-and-me-requires-the-token.md)).

**Why an agent.** It speeds up the mechanical part and makes it cheap to check a claim by running it instead of assuming it. The judgment about what to build, what to leave out and what is good enough stayed with me.
