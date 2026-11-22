# Infra

Everything needed to run kb-agent outside the source code: container images and the local development stack.

```
Infra/
  .docker/
    compose.yml               # local development stack
    dev/backend.Dockerfile    # development image of the backend containers
    backend.Dockerfile        # production images of the backend (api)
    frontend.Dockerfile       # production image of the web and admin apps
    nginx/default.conf        # nginx configuration of the frontend image
```

## Local development stack

[Docker Compose](https://docs.docker.com/compose/) runs the backing services and the backend in containers. The Angular apps run on the host.

| Service | Container | What it is for | Local address | Docs |
|---|---|---|---|---|
| `postgres` | `postgres` | PostgreSQL 18 with the pgvector extension: application data, full-text and vector search, job queue | `localhost:5432` | [PostgreSQL](https://www.postgresql.org/docs/18/), [pgvector](https://github.com/pgvector/pgvector) |
| `valkey` | `valkey` | Valkey (Redis-compatible): backplane for real-time updates across API instances | `localhost:6379` | [Valkey](https://valkey.io/docs/) |
| `mailpit` | `mailpit` | Fake SMTP server: catches every email the application sends, and shows it in a web UI | SMTP `localhost:1025`, UI <http://localhost:8025> | [Mailpit](https://mailpit.axllent.org/docs/) |
| `seaweedfs` | `seaweedfs` | S3-compatible object storage for uploaded documents | S3 API `localhost:8333` | [SeaweedFS S3 API](https://github.com/seaweedfs/seaweedfs/wiki/Amazon-S3-API) |
| `api` | `api` | The backend API, run with `dotnet watch` (hot reload) | <http://localhost:5000>, Swagger UI <http://localhost:5000/swagger> | [dotnet watch](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-watch) |
| `dashboard` | `dashboard` | Aspire Dashboard: logs, traces and metrics received via OpenTelemetry (optional, in memory only) | <http://localhost:18888> | [Aspire Dashboard](https://aspire.dev/dashboard/standalone/) |

- Ports are published on `127.0.0.1` only. All values in `compose.yml` (passwords included) are local development values, never used elsewhere.
- The repository is mounted into the `api` container, so every change is rebuilt and reloaded automatically. Build output and the NuGet package cache live in Docker volumes.
- Secrets (API keys, license keys) are never written in the repository: they are read from the host's [user secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets), mounted read-only into the backend containers.
- The Angular dev servers forward `/api` calls to the API, so the browser sees a single origin (see `Frontend/proxy.conf.json` and the [Angular CLI docs](https://angular.dev/tools/cli/serve)).

## Prerequisites

- [Docker Desktop with the WSL2 backend](https://docs.docker.com/desktop/features/wsl/).
- The repository cloned inside the WSL2 filesystem (e.g. `~/src/kb-agent`), not on a Windows path: file changes then reach the containers natively and builds are faster.
- The .NET SDK of `Backend/global.json` and the Node version of `Frontend/.nvmrc`, installed in WSL.
- Once, the user secrets folder (the stack refuses to start without it):

```bash
mkdir -p ~/.microsoft/usersecrets
```

## Running locally

From the repository root:

```bash
docker compose -f Infra/.docker/compose.yml up -d        # services and API
docker compose -f Infra/.docker/compose.yml ps           # status and health
docker compose -f Infra/.docker/compose.yml logs -f api  # API output, rebuilds included

cd Frontend
npm run start:web             # web app:   http://localhost:4200
npm run start:admin           # admin app: http://localhost:4201/admin/
```

The first start takes a few minutes: the development image is built and the NuGet packages are restored.

With the observability dashboard:

```bash
docker compose -f Infra/.docker/compose.yml --profile observability up -d
```

Stopping:

```bash
docker compose -f Infra/.docker/compose.yml --profile observability down       # keeps the data
docker compose -f Infra/.docker/compose.yml --profile observability down -v    # also deletes database, files and caches
```

## Debugging

The development image contains the .NET debugger. In VS Code, with the stack running, start the **Attach to api (Compose)** configuration (`.vscode/launch.json`): breakpoints in the backend code are hit inside the container. See [attaching to remote processes](https://github.com/dotnet/vscode-csharp/wiki/Attaching-to-remote-processes).

The **Open web (localhost:4200)** and **Open admin (localhost:4201)** configurations start the Angular dev server (`.vscode/tasks.json`) and open the app in a Chrome window with the debugger attached, so breakpoints in the frontend code work too.

## Production images

The release workflow (`.github/workflows/release.yml`) builds the production images, scans them with [Grype](https://github.com/anchore/grype) and pushes them to GitHub Container Registry. They can also be built locally, from the repository root:

```bash
docker build -f Infra/.docker/backend.Dockerfile --target api --build-arg GIT_SHA=$(git rev-parse HEAD) -t kb-agent/api:local .
docker build -f Infra/.docker/frontend.Dockerfile --target frontend -t kb-agent/frontend:local .
```

| Image | Base | What it contains |
|---|---|---|
| `api` | [.NET ASP.NET Core runtime, Ubuntu chiseled](https://learn.microsoft.com/en-us/dotnet/core/docker/container-images) (no shell, non-root) | the backend API, listening on port 8080 |
| `frontend` | [nginx unprivileged](https://github.com/nginx/docker-nginx-unprivileged) (non-root) | the `web` app at `/` and the `admin` app at `/admin/`, on port 8080 |

Both images run with a read-only root filesystem; the only writable path they need is `/tmp`:

```bash
docker run --rm --read-only --tmpfs /tmp -p 127.0.0.1:8080:8080 kb-agent/frontend:local
```

### Vulnerability scan

The release workflow scans every image with Grype before pushing it: a first scan lists every finding, a second one fails on high and critical vulnerabilities that already have a fix. The same scans run locally with the Grype container, at the version pinned in the workflow, on an image built as above:

```bash
docker run --rm -v /var/run/docker.sock:/var/run/docker.sock anchore/grype:v0.121.3 kb-agent/api:local
docker run --rm -v /var/run/docker.sock:/var/run/docker.sock anchore/grype:v0.121.3 kb-agent/api:local --only-fixed --fail-on high
```

The vulnerability database is downloaded at every run; adding `-v grype-db:/.cache/grype` keeps it between runs.
