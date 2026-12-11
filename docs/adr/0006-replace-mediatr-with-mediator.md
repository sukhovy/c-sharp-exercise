# ADR 0006: Replace MediatR with Mediator

Status: accepted, 2026-12-11. Replaces [ADR 0001](0001-use-mediatr-12.5.0.md).

## Context

ADR 0001 chose MediatR and pinned it to 12.5.0, because the license of the library changed after that version:

- 12.5.0, published on 2025-04-01, is under Apache-2.0.
- 13.0.0, published on 2025-07-02, and every later version come with their own license file. It offers two options: the Reciprocal Public License 1.5, which obliges us to publish the source of the software built with the library, or a commercial license agreement with the vendor.

The pin kept the license free, but it froze the library. No 12.x version has come out after 12.5.0, and the current version is 15.0.0. Every fix and every adjustment to a new .NET version now lands only in the versions with the new license. A component that every request passes through would stay on a version from April 2025 for as long as the application lives.

ADR 0001 named [Mediator](https://github.com/martinothamar/Mediator) as the alternative and did not choose it, because the cost and the risks of replacing a library have to be understood first. They are measured now, see the consequences.

## Decision

Replace MediatR with Mediator 3.0.2, which is under the MIT license.

- `Mediator.Abstractions` is referenced by Application. It has the interfaces: `IRequest<T>`, `IRequestHandler<,>`, `ISender`.
- `Mediator.SourceGenerator` is referenced by Infrastructure, where `AddMediator()` is called. It generates the code that finds the handler of a request, and the registration of the handlers, when the project is built.

## Alternatives

**Stay on MediatR 12.5.0.** No work today. Not chosen for the reason in the context: the version is free only because it is frozen.

**Update MediatR and accept its new license.** Publishing our source under RPL 1.5 or signing a commercial agreement is a legal and a purchasing decision. A library with the same interfaces and an MIT license makes that decision unnecessary.

## Consequences

The cost of the move, as measured in this solution:

- Requests and endpoints did not change. The interfaces have the same names, so `IRequest<T>` and `ISender` now come from another namespace.
- The eight handlers return `ValueTask<T>` instead of `Task<T>`.
- One line of registration changed, plus the package references and two global usings. 14 files in total.
- All 58 tests pass without a change to any of them.

What is different from MediatR:

- **A request without a handler fails the build** (diagnostic `MSG0005`; warnings are errors in this solution). With MediatR it failed at run time, on the first request of that type. Checked by adding such a request.
- **No reflection.** MediatR scanned the assembly for handlers at startup and looked the handler up by type on every request. Here both are generated code. We did not measure the difference: in this application a call to the upstream API takes tens of milliseconds, so the gain is not what decided this.
- **Handlers are singletons by default**, with MediatR they were transient. That fits here: the handlers keep no state and the services they call are singletons too. A handler that needs a scoped dependency, such as a database context, requires `ServiceLifetime.Scoped` in the options of `AddMediator()`.

Risks:

- Mediator has fewer users than MediatR and is maintained mostly by one author. The way out is cheap: handlers are plain classes behind two interfaces, and this move shows what a replacement costs.
- On a larger project the caution of ADR 0001 still holds. Pipeline behaviours, notifications and handler lifetimes work differently in the two libraries and have to be checked before a move. This solution uses none of the first two.
