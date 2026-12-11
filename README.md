# CSharpApp

An ASP.NET Core API on .NET 10 that serves data from <https://dummyjson.com>.

A solution to a take-home assignment, see [docs/ASSIGNMENT.md](docs/ASSIGNMENT.md).

## Run

Requires the .NET 10 SDK.

```
dotnet run --project CSharpApp.Api
```

Then open <http://localhost:5225/api/v1/getproducts>.

`/api/v1/me` requires a token. Log in with dummyjson's public test user and send the `accessToken` from the answer as a Bearer token:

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

## Endpoints

| Method | Route | Answer |
|---|---|---|
| GET | `/api/v1/getproducts` | all products |
| GET | `/api/v1/getproduct/{id}` | one product, 404 for an unknown id |
| POST | `/api/v1/createproduct` | 201 with the created product, 400 for an invalid one |
| GET | `/api/v1/getcategories` | categories with slug, name and url |
| GET | `/api/v1/getcategorylist` | category slugs |
| GET | `/api/v1/getproductsbycategory/{slug}` | products of one category |
| POST | `/api/v1/login` | an access token, 401 for wrong credentials |
| GET | `/api/v1/me` | the profile of the caller, 401 without a valid token |
| GET | `/health/live` | 200 while the process runs |
| GET | `/health/ready` | 200 while the upstream API answers too |

[CSharpApp.Api.http](CSharpApp.Api/CSharpApp.Api.http) has a request for each of them.

## Design decisions

- **`HttpClient` from `IHttpClientFactory`, settings through `IOptions`.** The original service created one `HttpClient` with `new` and set `BaseAddress` on every request, so every call after the first returned 500. The retry and handler lifetime settings from `appsettings.json` were never applied. Now a named client is configured once, and tests can replace its network.
- **Retries, timeouts and a circuit breaker for upstream calls.** The standard handler of `Microsoft.Extensions.Http.Resilience`, which replaces `Microsoft.Extensions.Http.Polly` and its deprecated dependency. An attempt is cut off after 3 seconds and the whole call after 10; both are settings. POST, PUT, PATCH and DELETE are not retried: repeating them could apply a change twice.
- **Rate limiting.** The built-in middleware of ASP.NET Core answers 429 before the upstream API is called: 100 requests per minute per client address for the API, 5 for `/login`. The health checks are not limited.
- **CQRS with Mediator.** MediatR changed its license after 12.5.0, so the solution moved to Mediator: the same interfaces, an MIT license and handler lookup generated at build time. See [ADR 0006](docs/adr/0006-replace-mediatr-with-mediator.md).
- **The layers are kept as in the original**, as the assignment asks. The services that call the upstream API stay in Application behind interfaces from Core, where `ProductsService` already was. A handler is the entry point of a use case and calls a service. Every handler is one line today, because every use case is one upstream call.
- **New endpoints keep the original route naming.** See [ADR 0002](docs/adr/0002-keep-original-route-naming.md).
- **.NET 10 and C# 14 features in use.** Built-in validation of minimal API requests instead of FluentValidation ([ADR 0003](docs/adr/0003-built-in-request-validation.md)), C# 14 extension members for service registration and endpoint mapping, OpenAPI 3.1 documents, the `.slnx` solution format, and `dotnet test` on Microsoft.Testing.Platform.
- **JWT: the caller logs in, and `/api/v1/me` requires the token.** `POST /api/v1/login` passes the caller's username and password to the upstream API and returns the access token. `GET /api/v1/me` passes that token to the upstream `/auth/me` and returns the profile; without a token the upstream API accepts, the answer is 401. See [ADR 0005](docs/adr/0005-caller-logs-in-and-me-requires-the-token.md).
  - **This departs from one sentence of the assignment**, which says to use the credentials from `appsettings.json`. The reason is the first item under [Security and performance concerns](#security-and-performance-concerns). The credentials are the same ones, of dummyjson's public test user; the caller sends them.
  - The attached Postman and Insomnia collections work unchanged: they already send a Bearer token to our `/me`.
- **Integration performance middleware.** It logs every call to the upstream API (method, address, result, duration) and, per request, the number of calls and their total time, all with the `TraceId` of the incoming request. It measures nothing by hand: it reads the activities `HttpClient` already reports, the same data OpenTelemetry would export. See [ADR 0004](docs/adr/0004-measure-upstream-calls-from-httpclient-activities.md).
- **Request logging.** Serilog writes one summary line per incoming request. All log lines of a request carry the same `TraceId`.
- **Error handling.** `AddProblemDetails()` and `UseExceptionHandler()` turn an unhandled exception into a ProblemDetails response with status 500 and log it once. The `traceId` in the response is the one in the logs.
- **Health checks.** `/health/live` runs no checks, so an upstream outage does not get a healthy instance restarted. `/health/ready` also calls the upstream API, with a 5 second timeout.
- **Cancellation.** The request's `CancellationToken` reaches the upstream call, so an aborted request stops it too.
- **One rule for `record` and `class`.** A type that only carries data (a DTO, settings, a request) is a `sealed record` with `init` properties. A type with behaviour (a service, a handler, a middleware) is a `sealed class`.
- **Fixes in the original code.** Product images were always empty, each request wrote a log line per product, and the response was buffered into a string before parsing.

## Security and performance concerns

- **Credentials in `appsettings.json` mean a stored password and an open `/me`.** If the application logs in with its own credentials, as the assignment says, `/me` returns the profile to anyone who asks, and the repository and the Docker image contain a password. Solved: the caller logs in and sends the token, and the application stores no credentials. A `/me` request is also one upstream call instead of two: about 50 ms instead of 320 to 370 ms.
- **Login attempts and requests with a made-up token cost an upstream call.** Only the upstream API can check a password or a token. Solved with the rate limits above. Behind a proxy the forwarded headers have to be enabled: without them every caller has the address of the proxy, and they all share one limit.
- **An upstream API that does not answer holds our requests.** An attempt had only the 100 second default of `HttpClient`. Solved with the timeouts above. Measured with an upstream address that does not answer: a GET fails after 9.4 seconds, three attempts of 3 seconds, and a POST after 3 seconds.
- **Passwords and tokens pass through this API, and it listens on plain HTTP.** Neither is written to the logs. The rest belongs to the deployment: a proxy or an ingress in front that opens only the HTTPS port. Redirecting to HTTPS, the `UseHttpsRedirection()` line commented out in the original code, is not enough: by then the password or token has already travelled unencrypted.
- **`getproducts` returns every product in one response.** Not solved. Today that is 194 products: about 300 KB read from the upstream API and 126 KB sent to the caller on every request. `getproductsbycategory` works the same way. Solution: paging with `limit` and `skip`, which the upstream API already supports. It changes what the original endpoint returns, so it needs a decision first.

## Future improvements

- **More specific error responses.** Every failure of the upstream API becomes 500 now. An `IExceptionHandler` can map a failed upstream call to 502 and a timeout to 504. `UseStatusCodePages()` gives responses without a body, such as 404 for an unknown product, a ProblemDetails body.
- **Compression.** The upstream API sends the product list as 306 KB, and as 46 KB when asked to compress it; our response is 126 KB. Both sides have a ready switch: automatic decompression on the `HttpClient` handler and the response compression middleware.
- **Metrics and tracing with OpenTelemetry.** .NET 10 already publishes metrics for memory, CPU, the thread pool and HTTP durations, and `HttpClient` reports the activities our middleware reads. OpenTelemetry can export both with no custom code. With the `Azure.Monitor.OpenTelemetry.AspNetCore` package they appear in Application Insights.

## AI usage

The work was done with Claude Code, an AI coding agent, under the rules in [CLAUDE.md](CLAUDE.md). I set those rules: the agent never commits, a change stays small enough to review, and the layers of Clean Architecture are kept.

- **The agent** wrote the code, the tests and the drafts of the documentation, and ran the checks: builds, tests, the application against the live upstream API and the Docker image.
- **I** set the scope, made the design decisions, reviewed every change and made every commit.

Many of my decisions replaced what the agent had proposed or already written. Three examples:

- **Integration performance middleware.** It reads the data the platform already has, instead of the agent's `DelegatingHandler` with a stopwatch ([ADR 0004](docs/adr/0004-measure-upstream-calls-from-httpclient-activities.md)).
- **Route naming.** The original naming is kept, instead of the REST routes the agent started with ([ADR 0002](docs/adr/0002-keep-original-route-naming.md)).
- **Authentication.** `/me` requires the caller's token, instead of the literal reading of the assignment the agent implemented first ([ADR 0005](docs/adr/0005-caller-logs-in-and-me-requires-the-token.md)).

**Why an agent.** It speeds up the mechanical part and makes it cheap to check a claim by running it instead of assuming it. The judgment about what to build, what to leave out and what is good enough stayed with me.
