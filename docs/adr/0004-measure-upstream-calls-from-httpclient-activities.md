# ADR 0004: Measure upstream calls from the activities HttpClient already reports

Status: accepted, 2026-12-11

## Context

The assignment asks to measure and log the performance of the integrations, and to create a middleware for it.

The idea for the solution came from Application Insights: it collects outgoing (dependency) requests with their timings automatically, with no measuring code in the application. That means the platform already has ready mechanisms to get information about outgoing requests. `HttpClient` reports every request it sends as an `Activity` with the method, address, result and duration. This is the data OpenTelemetry and Application Insights collect.

## Decision

A middleware of our own, `IntegrationPerformanceMiddleware`, reads these activities through an `ActivityListener`. Each upstream call is logged as soon as it finishes. At the end of an incoming request the middleware logs what only it can know, because it sees the whole request: how many upstream calls the request made and how long they took in total. Nothing is measured by hand and no package is added.

## Example

The log of one request to `/api/v1/me`, which logs in to the upstream API and then reads the profile. Only the trace id (shortened) and the message of each line are shown; the real lines are JSON with more fields.

```
cc1fa868  Upstream "POST" "https://dummyjson.com/auth/login" responded 200 in 220.7284 ms
cc1fa868  Upstream "GET" "https://dummyjson.com/auth/me" responded 200 in 70.4100 ms
cc1fa868  Upstream calls: 2, 291.1384 ms in total
cc1fa868  HTTP "GET" "/api/v1/me" responded 200 in 367.8855 ms
```

The first three lines come from the middleware. The last one is the request summary of Serilog request logging.

## Alternatives

A `DelegatingHandler` with a stopwatch on the named client. Not chosen because it measures by hand what the platform already measures, and it sits in the pipeline of the HTTP client, not in the request pipeline where the assignment asks for a middleware.

OpenTelemetry with the Azure Monitor exporter. It is the better tool for production: the same activities appear in Application Insights as dependencies next to the request that caused them. Not chosen now because it needs an Azure resource and a connection string; it is listed in the README under future improvements. The middleware does not get in its way: both read the same activities.

## Consequences

Each call to the upstream API is one log line, and each request that made such calls gets a line with their number and total time. All of them carry the `TraceId` of the incoming request, so the time spent in the upstream API can be seen next to the duration of the request. Each retry attempt is a separate call. If a request ever makes upstream calls in parallel, their total can be longer than the request itself.

The middleware depends on the names `HttpClient` gives to its activity source and tags (`System.Net.Http`, `http.request.method`, `url.full`, `http.response.status_code`, `error.type`). They follow the OpenTelemetry conventions, but if they change, the log lines lose those fields.

The tests replace the network below the part of `HttpClient` that creates the activities. So the automated test reports an activity itself, and the link to the real `HttpClient` was checked by running the application.
