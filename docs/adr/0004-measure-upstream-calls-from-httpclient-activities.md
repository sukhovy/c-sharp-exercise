# ADR 0004: Measure upstream calls from the activities HttpClient already reports

Status: accepted, 2026-12-11

## Context

The assignment asks to measure and log the performance of the integrations, and to create a middleware for it.

The idea for the solution came from Application Insights: it collects outgoing (dependency) requests with their timings automatically, with no measuring code in the application. That means the platform already has ready mechanisms to get information about outgoing requests. `HttpClient` reports every request it sends as an `Activity` with the method, address, result and duration. This is the data OpenTelemetry and Application Insights collect.

## Decision

A middleware of our own, `IntegrationPerformanceMiddleware`, reads these activities through an `ActivityListener`. Each upstream call is logged as soon as it finishes. At the end of an incoming request the middleware logs what only it can know, because it sees the whole request: how many upstream calls the request made and how long they took in total. Nothing is measured by hand and no package is added.

## Example

The log of one request to `/api/v1/me`, which reads the profile from the upstream API with the caller's token. Only the trace id (shortened) and the message of each line are shown; the real lines are JSON with more fields.

```
43f106e0  Upstream "GET" "https://dummyjson.com/auth/me" responded 200 in 49.8228 ms
43f106e0  Upstream calls: 1, 49.8228 ms in total
43f106e0  HTTP "GET" "/api/v1/me" responded 200 in 56.3426 ms
```

The first two lines come from the middleware. The last one is the request summary of Serilog request logging.

When this decision was made, `/me` also logged in to the upstream API on every request, so the same log had two upstream calls and a total of 291 ms. [ADR 0005](0005-caller-logs-in-and-me-requires-the-token.md) removed that login.

## Alternatives

A `DelegatingHandler` with a stopwatch on the named client. Not chosen because it measures by hand what the platform already measures, and it sits in the pipeline of the HTTP client, not in the request pipeline where the assignment asks for a middleware.

OpenTelemetry with the Azure Monitor exporter. It is the better tool for production: the same activities appear in Application Insights as dependencies next to the request that caused them. Not chosen now because it needs an Azure resource and a connection string; it is listed in the README under future improvements. The middleware does not get in its way: both read the same activities.

## Consequences

Each call to the upstream API is one log line, and each request that made such calls gets a line with their number and total time. All of them carry the `TraceId` of the incoming request, so the time spent in the upstream API can be seen next to the duration of the request. Each retry attempt is a separate call. If a request ever makes upstream calls in parallel, their total can be longer than the request itself.

The middleware depends on the names `HttpClient` gives to its activity source and tags (`System.Net.Http`, `http.request.method`, `url.full`, `http.response.status_code`, `error.type`). They follow the OpenTelemetry conventions, but if they change, the log lines lose those fields.

The tests replace the network below the part of `HttpClient` that creates the activities. So the automated test reports an activity itself, and the link to the real `HttpClient` was checked by running the application.
