# Project BlueWater
Project BlueWater started out as a port of the old Gyas site. Functionally the old site works pretty well, but it has accumulated technical debt and has received few updates.

## Goals
 - Keep BlueWater agnostic to any club. It's not just the Gyas site; it can also serve other clubs (for example, Oud Gyas).
 - Stay in line with the old functionality, while improving on it.
 - Make migrating from the old site possible, without copying the existing data structures 1:1
 - Cloud native - Ability to run based in a cloud native enviroment, but with local fallbacks to make local development easy.

 This means that there is room for improvement where needed, but also that we ensure that we know what works is kept.

## Screenshots
| Home | Fleet management |
| --- | --- |
| <img src="docs/screenshots/home/home.png" width="400" alt="Home page"> | <img src="docs/screenshots/fleet/fleet.png" width="400" alt="Fleet management"> |

More in [docs/screenshots.md](docs/screenshots.md).

## Architecture
```mermaid
flowchart LR
    Browser --> Frontend["Frontend<br/>SvelteKit"]
    Frontend -->|REST / OpenAPI| Api["Backend API<br/>.NET 10 / ASP.NET Core"]
    Api -->|EF Core| Db[(PostgreSQL)]
    Api --> Files[("File storage<br/>local disk or S3")]
    Api -->|SMTP| Mail[Mail server]
```

The frontend's API client is generated from the backend's OpenAPI spec with NSwag (`pnpm generate:api`).

## Repository layout
| Folder | Contents |
| --- | --- |
| [`backend/`](backend/README.md) | .NET 10 API solution (Api, Core, Domain, Infra, Tests) |
| [`frontend/`](frontend/README.md) | SvelteKit site |
| [`tools/`](tools/README.md) | Dev services, Docker Compose and Kubernetes examples |

## Dependencies
Install these before working on BlueWater locally:

| Dependency | Version | Used for |
| --- | --- | --- |
| [.NET SDK](https://dotnet.microsoft.com/download) | 10.0 | Building, running and testing the backend |
| [Node.js](https://nodejs.org/) | 26 (the version the frontend Docker image uses) | Running the frontend |
| [pnpm](https://pnpm.io/) | 10.18.0 (pinned in `frontend/package.json`; `corepack enable` installs it) | Frontend package manager |
| [Docker](https://www.docker.com/) with Docker Compose | recent | Dev services: PostgreSQL (5432), MailHog (SMTP 1025, web UI 8025), and an optional SeaweedFS S3 server (8333) |

Optional, only needed for some tasks:

| Dependency | Install | Used for |
| --- | --- | --- |
| NSwag CLI | `npm install -g nswag` | `pnpm generate:api`, which regenerates the frontend API client (the backend must be running) |
| EF Core CLI | `dotnet tool install --global dotnet-ef` | Adding and applying database migrations |
| Playwright browsers | `pnpm exec playwright install` (in `frontend/`) | Running the E2E tests (`pnpm test:e2e`) |

Everything else (NuGet and npm packages) is restored by `dotnet build` and `pnpm install`.

## Getting started

1. Start the dev services (Postgres, MailHog):
   ```
   cd tools/dev-tools
   docker compose up -d db mailhog
   ```
2. Start the API (migrations run on startup; in Development an `admin@example.com` / `admin` user is seeded):
   ```
   cd backend
   dotnet run --project src/Bluewater.Api
   ```
3. Start the frontend (copy `.env.example` to `.env` first):
   ```
   cd frontend
   pnpm install
   pnpm dev
   ```

See the `README.md` in `backend/`, `frontend/` and `tools/dev-tools/` for details.
