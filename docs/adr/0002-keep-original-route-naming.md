# ADR 0002: Keep the original route naming for new endpoints

Status: accepted, 2026-12-11

## Context

The original API has one endpoint, `GET /api/v1/getproducts`, with the action in the address. The assignment adds more: one product, product creation, categories and `/me`.

The collections that come with the assignment call our API at two addresses only: `/api/v1/getproducts` and `/api/v1/me`. The addresses of the other endpoints are ours to choose.

## Decision

New endpoints follow the naming of the existing one: the action and the resource in a single lower-case segment.

- `GET /api/v1/getproduct/{id}`
- `POST /api/v1/createproduct`
- `GET /api/v1/getcategories`

`/api/v1/me` gets exactly this address, because the collections call it. Everything stays in API version 1.

## Alternatives

**REST-style routes:** `GET /products/{id}`, `POST /products`, `GET /categories`. It is the more common convention for HTTP APIs, and the upstream API itself uses resource addresses. Not chosen because the existing endpoint is not REST and has to keep its address, so REST routes for the new endpoints would leave the API with two naming styles.

**REST-style routes in API version 2**, with v1 left as it is. It would give each version one naming style. Not chosen because a new version is for changes that break existing clients, and these changes only add endpoints. The assignment's own collection also places the new `/me` endpoint in v1.

## Consequences

The API has one naming style. The price is that the HTTP method repeats what the address already says.

Routes are defined only in the Api project, so moving to REST later does not affect the Application and Core layers. That move would be a new API version.
