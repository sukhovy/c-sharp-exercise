# ADR 0001: Use MediatR 12.5.0 for CQRS

Status: replaced by [ADR 0006](0006-replace-mediatr-with-mediator.md), 2026-12-11

## Context

The assignment lists CQRS as a strong plus. The original solution already referenced MediatR but did not use it. We took the unused package as a hint to implement CQRS with this particular library.

MediatR 12.5.0 is the last version under Apache-2.0; from 13.0.0 the package has commercial license terms.

## Decision

Use MediatR, pinned to 12.5.0, the latest version with a free license.

## Alternative

[Mediator](https://github.com/martinothamar/Mediator), a source-generated library with a similar API and an MIT license. Its advantage is performance: dispatch is generated at compile time instead of going through reflection. Not chosen because replacing a library the solution already relies on needs to be agreed with the team, and on a large project its risks and costs have to be understood first.

## Consequences

The version is pinned on purpose: moving to 13 or later is a licensing decision, not a routine package update.
