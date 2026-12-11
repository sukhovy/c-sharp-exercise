# ADR 0005: The caller logs in, and `/me` requires the caller's token

Status: accepted, 2026-12-11

## Context

The assignment asks to support the JWT auth of the upstream API with the credentials from `appsettings.json`, and to expose `/me`, which returns the authenticated user's profile by calling the upstream `/auth/me` with the bearer token.

The first version followed that text literally. The application kept the username and password in its configuration, logged in to the upstream API itself on every `/me` request and returned the profile to whoever asked. The caller sent nothing.

That left the application with no security of its own:

- `/me` was open: anyone who could reach the API got the profile of the configured user, with the email.
- The application had to keep a password, first in `appsettings.json`, later in a development-only file and environment variables.
- JWT protected nothing a caller could see. The token existed only between the application and the upstream API.

The collections attached to the assignment already point the other way: their request to our `/me` sends a Bearer token, the one their login request to dummyjson has just saved.

## Decision

The caller authenticates, not the application.

- `POST /api/v1/login` takes `username` and `password` from the caller, passes them to the upstream `/auth/login` and returns the access token. The upstream API rejects wrong credentials with 400; our API answers 401.
- `GET /api/v1/me` requires `Authorization: Bearer <token>`. Without it the answer is 401 and the upstream API is not called. With it the token is passed to the upstream `/auth/me`. If the upstream API answers 401, because the token is invalid or expired, our API answers 401 too.
- The application stores no credentials. `Username` and `Password` are removed from the settings, the configuration files and the Docker command.

`login` is named like the other endpoints, see [ADR 0002](0002-keep-original-route-naming.md).

## Alternatives

**Keep the first version**, a service account in the configuration. It is the literal reading of the assignment. Not chosen for the reasons in the context: an open `/me` and a stored password.

**A login endpoint without a body** that logs in with the configured credentials and returns the token. It keeps the credentials in `appsettings.json`, as the assignment says. Not chosen because it only looks like security: anyone gets a token with one request, and a token that used to stay on the server is now handed out.

**Check the token in our application** with the JWT bearer authentication of ASP.NET Core. It would reject a bad token without a call to the upstream API. Not possible: the tokens are signed with a secret that only dummyjson has (HS256), so nobody else can check the signature. Trusting what a token says without checking its signature would be worse than not reading it.

**Issue our own tokens**, with our own users and keys. That is an identity system of our own; the assignment asks to support the auth of the upstream API, not to replace it.

## Consequences

`/me` is no longer open, and the application has no secret to leak. A `/me` request makes one upstream call instead of two: the login on every request is gone.

This departs from one sentence of the assignment: the credentials are no longer read from `appsettings.json`. They are the same ones, those of dummyjson's public test user (`emilys` / `emilyspass`), but the caller sends them. The README, the tests and the attached collections use them.

The attached collections work unchanged: a token obtained from dummyjson directly and one obtained from our `/login` are the same kind of token, and `/me` accepts both.

The upstream API is the only one that can tell whether a token is valid, so every `/me` request costs an upstream call, also one with a made-up token. Login attempts had no limit either. Both are covered by rate limiting, added after this decision: 100 requests per minute per client address for the API and 5 for `/login`, see the README.

Passwords and tokens now pass through this API, so callers must reach it over HTTPS only. The right way is not to listen on HTTP for callers at all: a proxy or an ingress in front opens only the HTTPS port, so a caller with `http://` in the address cannot connect and sends nothing. Redirecting from HTTP to HTTPS, which is what the `UseHttpsRedirection()` line commented out in the original code does, is not enough for an API: the redirect answers a request whose password or token has already travelled unencrypted. This belongs to the deployment, not to the code of this application; the README lists it under security concerns.
