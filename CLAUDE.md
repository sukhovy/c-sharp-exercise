# CLAUDE.md

## Architecture

The project follows Clean Architecture. Dependencies point inwards only:

```
Api -> Infrastructure -> Application -> Core
```

| Project | Contains |
|---|---|
| `CSharpApp.Core` | DTOs, interfaces, settings |
| `CSharpApp.Application` | use cases: Mediator requests and handlers, services behind Core interfaces |
| `CSharpApp.Infrastructure` | service registration, HTTP client configuration, resilience |
| `CSharpApp.Api` | endpoints, middleware, application startup |

- When an inner layer needs something from an outer one, declare an interface in Core and implement it further out.
- An endpoint does no work of its own: it sends a request through `ISender` and returns the result.
- A handler depends on interfaces from Core, not on concrete classes.

## Commits

- The agent never commits or pushes. It prepares the change and proposes a commit message; the author reviews and commits.
- Messages follow Conventional Commits.
- One logical change per commit, small enough to review quickly: aim for 5 to 10 files.
