# Bluewater

Backend for Bluewater, a replacement for the legacy rowing club web application. It will eventually cover membership, scheduling, and fleet operations for the club.

## Tech stack

- .NET 10 / ASP.NET Core Web API
- EF Core with Npgsql (PostgreSQL)
- ASP.NET Core Identity + JWT bearer auth
- OpenAPI docs served via Scalar (`/scalar`)

## Project structure

```
Bluewater.Api     ASP.NET Core host, controllers, DI composition root
Bluewater.Core    Application services, DTOs
Bluewater.Infra   EF Core DbContext, Identity, JWT token service
Bluewater.Domain  Domain/Identity entities
```

See `CLAUDE.md` for more detail on the architecture and current scaffold state.

## Request flow

```mermaid
flowchart LR
    Client([Client]) --> Middleware["Middleware<br/>CORS, auth"]
    Middleware --> Controller[Controller]
    Controller --> Service[Service]
    Service --> Infra["Infra<br/>database, files, mail"]
    Service -. exception .-> Filters[Exception filters]
    Filters -. error response .-> Client
```

Controllers stay thin: they map HTTP to service calls and return DTOs. Business rules and validation live in the services. Exceptions are turned into HTTP responses by the filters registered in `Program.cs`.
