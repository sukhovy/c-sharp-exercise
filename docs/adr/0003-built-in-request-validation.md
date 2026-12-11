# ADR 0003: Validate requests with the built-in ASP.NET Core 10 validation

Status: accepted, 2026-12-11

## Context

Creating a product needs validation on our side: the upstream API validates nothing and answers 201 even to an empty object.

The original solution referenced FluentValidation but did not use it. ASP.NET Core 10 adds built-in validation for minimal APIs, and the assignment asks to take advantage of .NET 10 features.

## Decision

Use the built-in validation: `AddValidation()` at startup and data annotation attributes on the request, here `CreateProductCommand`. Remove the unused FluentValidation packages.

## Alternative

FluentValidation. It expresses complex rules better: conditional, cross-field and asynchronous ones, each in its own validator class. Not chosen because the rules here are two simple ones (a title is required, a price is greater than zero), and FluentValidation needs a validator class, its registration and a place that calls it, where the built-in validation needs two attributes.

This differs from the other unused package, MediatR. There the platform offers no replacement, so a library stayed: first MediatR itself ([ADR 0001](0001-use-mediatr-12.5.0.md)), then Mediator ([ADR 0006](0006-replace-mediatr-with-mediator.md)). Here .NET 10 has one.

## Consequences

An invalid request is answered with 400 and a ProblemDetails body that lists the errors per field, without any code of ours. The upstream API is not called.

The rules live as attributes on the command. If they outgrow attributes, FluentValidation is the option to come back to.
