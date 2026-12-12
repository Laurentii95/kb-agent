# Infra

Everything needed to run kb-agent outside the source code: container images, the local development stack and the Kubernetes packaging.

```
Infra/
  .docker/
    compose.yml               # local development stack
    postgres/roles.sql        # local database roles, created when the database volume is initialized
    dev/backend.Dockerfile    # development image of the backend containers
    backend.Dockerfile        # production images of the backend (api, worker, migrations)
    frontend.Dockerfile       # production image of the web and admin apps
    nginx/default.conf        # nginx configuration of the frontend image
  .k8s/
    cluster/local.yaml        # local k3d cluster, with the pinned k3s version
    platform/                 # cluster components: Traefik Gateway API, public gateway, CloudNativePG
    base/                     # kb-agent: namespace, api, worker, frontend, database, HTTP route
    overlays/local/           # local k3d values: locally built images, hostname, small volumes, Mailpit
```

## Local development stack

[Docker Compose](https://docs.docker.com/compose/) runs the backing services and the backend in containers. The Angular apps run on the host.

| Service | Container | What it is for | Local address | Docs |
|---|---|---|---|---|
| `postgres` | `postgres` | PostgreSQL 18 with the pgvector extension: application data, full-text and vector search, job queue | `localhost:5432` | [PostgreSQL](https://www.postgresql.org/docs/18/), [pgvector](https://github.com/pgvector/pgvector) |
| `valkey` | `valkey` | Valkey (Redis-compatible): backplane for real-time updates across API instances | `localhost:6379` | [Valkey](https://valkey.io/docs/) |
| `mailpit` | `mailpit` | Fake SMTP server: catches every email the application sends, and shows it in a web UI | SMTP `localhost:1025`, UI <http://localhost:8025> | [Mailpit](https://mailpit.axllent.org/docs/) |
| `seaweedfs` | `seaweedfs` | S3-compatible object storage for uploaded documents; the credentials are in `seaweedfs/s3.json` | S3 API `localhost:8333` | [SeaweedFS S3 API](https://github.com/seaweedfs/seaweedfs/wiki/Amazon-S3-API) |
| `seaweedfs-init` | `seaweedfs-init` | One-shot: creates the `kb-agent-local-documents` bucket if it does not exist, then exits; `api` and `worker` start only after it succeeds | | [SeaweedFS S3 buckets](https://github.com/seaweedfs/seaweedfs/wiki/S3-Bucket-Quota) |
| `embeddings` | `embeddings` | Hugging Face Text Embeddings Inference running BGE-M3: embeds document chunks and questions. The model is downloaded into the `embeddings-models` volume on first start | `localhost:8081` | [Text Embeddings Inference](https://huggingface.co/docs/text-embeddings-inference/), [BGE-M3](https://huggingface.co/BAAI/bge-m3) |
| `migrations` | `migrations` | One-shot: applies the EF Core migrations as the `migrations` role, then exits; `api` and `worker` start only after it succeeds | | [EF Core migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying) |
| `api` | `api` | The backend API, run with `dotnet watch` (hot reload) | <http://localhost:5000>, Swagger UI <http://localhost:5000/swagger> | [dotnet watch](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-watch) |
| `worker` | `worker` | The background worker, run with `dotnet watch`: runs the queued jobs and sends emails to Mailpit | health <http://localhost:5001/health/ready> | [dotnet watch](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-watch) |
| `dashboard` | `dashboard` | Aspire Dashboard: logs, traces and metrics received via OpenTelemetry (optional, in memory only) | <http://localhost:18888> | [Aspire Dashboard](https://aspire.dev/dashboard/standalone/) |

- Ports are published on `127.0.0.1` only. All values in `compose.yml` (passwords included) are local development values, never used elsewhere.
- The database has two roles, created by `postgres/roles.sql` when the `postgres-data` volume is first initialized: `migrations` owns the schema and is used only by the `migrations` service; `application` reads and writes data and owns nothing, so [Row-Level Security](https://www.postgresql.org/docs/18/ddl-rowsecurity.html) always applies to the API and the worker. A volume created before the roles existed must be recreated once: `docker compose -f Infra/.docker/compose.yml down -v`.
- The repository is mounted into the `api` and `worker` containers, so every change is rebuilt and reloaded automatically. Build output and the NuGet package cache live in Docker volumes.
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
- Once, the certificate that encrypts the [Data Protection keys](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/implementation/key-encryption-at-rest) stored in the database (the API refuses to start without it). It is self-signed and stored only in the user secrets; the private key never stays on disk:

```bash
dir=$(mktemp -d)
openssl req -x509 -newkey rsa:2048 -nodes -days 3650 -subj "/CN=kb-agent data protection" \
  -keyout "$dir/key.pem" -out "$dir/cert.pem"
dotnet user-secrets --project Backend/src/Backend.Api set "DataProtection:CertificatePem" "$(cat "$dir/cert.pem")"
dotnet user-secrets --project Backend/src/Backend.Api set "DataProtection:PrivateKeyPem" "$(cat "$dir/key.pem")"
rm -r "$dir"
```

  To rotate it, move the current values to `DataProtection:PreviousCertificatePem` and `DataProtection:PreviousPrivateKeyPem`, then set a new certificate: the previous one is used only to read the keys it encrypted, and is removed once they have expired (90 days).

## Secrets

Secrets have no defaults, and a process stops at startup if one it needs is missing. All other settings are committed in the `appsettings*.json` files of `Backend/src/Backend.Api` and `Backend/src/Backend.Worker`.

| Key | Required | Used by | Purpose | Local value |
|---|---|---|---|---|
| `DataProtection:CertificatePem`, `DataProtection:PrivateKeyPem` | yes | api | Certificate that encrypts the Data Protection keys, which protect sign-in cookies and tenants' LLM provider keys | user secrets (see Prerequisites) |
| `DataProtection:PreviousCertificatePem`, `DataProtection:PreviousPrivateKeyPem` | only while rotating | api | The previous certificate, kept to decrypt keys it encrypted | not set |
| `MediatR:LicenseKey` | in `Production` | api, worker | [MediatR](https://mediatr.io/) license key | not set |
| `ConnectionStrings:Default` | yes | api, worker | PostgreSQL connection as the `application` role | `compose.yml` |
| `ConnectionStrings:Migrations` | yes | migrations | PostgreSQL connection as the `migrations` role | `compose.yml` |
| `ConnectionStrings:Valkey` | yes | api, worker | Valkey connection | `compose.yml` |
| `ObjectStorage:AccessKey`, `ObjectStorage:SecretKey` | yes | api, worker | Object storage credentials | `appsettings.Development.json` (local SeaweedFS) |
| `Email:Username`, `Email:Password` | if the SMTP server requires authentication | worker | SMTP credentials | not set (Mailpit needs none) |

- The values in `compose.yml` and `appsettings.Development.json` are for local development only; real secrets belong in user secrets. In Kubernetes, secrets are read from Secrets (see Local Kubernetes, Deploying) and passed as environment variables, with `__` in place of `:`.
- LLM provider API keys aren't configuration: each tenant owner adds them in the `admin` app, and they're stored encrypted in the database.

## Running locally

From the repository root:

```bash
docker compose -f Infra/.docker/compose.yml up -d        # services and API
docker compose -f Infra/.docker/compose.yml ps           # status and health
docker compose -f Infra/.docker/compose.yml logs -f api  # API output, rebuilds included
docker compose -f Infra/.docker/compose.yml logs -f worker  # worker output: jobs run, retried or failed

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
docker build -f Infra/.docker/backend.Dockerfile --target worker --build-arg GIT_SHA=$(git rev-parse HEAD) -t kb-agent/worker:local .
docker build -f Infra/.docker/backend.Dockerfile --target migrations -t kb-agent/migrations:local .
docker build -f Infra/.docker/frontend.Dockerfile --target frontend -t kb-agent/frontend:local .
```

| Image | Base | What it contains |
|---|---|---|
| `api` | [.NET ASP.NET Core runtime, Ubuntu chiseled](https://learn.microsoft.com/en-us/dotnet/core/docker/container-images) (no shell, non-root) | the backend API, listening on port 8080 |
| `worker` | same as `api` | the background worker running the queued jobs (emails), with its health endpoints on port 8080 |
| `migrations` | .NET runtime dependencies, Ubuntu chiseled (no shell, non-root) | a self-contained [EF Core migration bundle](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying#bundles), run with `--connection <connection string of the migrations role>` |
| `frontend` | [nginx unprivileged](https://github.com/nginx/docker-nginx-unprivileged) (non-root) | the `web` app at `/` and the `admin` app at `/admin/`, on port 8080 |

Every image runs with a read-only root filesystem; the only writable path they need is `/tmp`:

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

## Local Kubernetes

The Kubernetes packaging is tested locally on [k3d](https://k3d.io/), which runs [k3s](https://docs.k3s.io/) in Docker containers. It is the same Kubernetes distribution used for the deployed environments, so the Traefik ingress with the [Gateway API](https://gateway-api.sigs.k8s.io/) and the [`HelmChart` resources](https://docs.k3s.io/helm) behave the same way.

| Folder | What it contains | Docs |
|---|---|---|
| `cluster/local.yaml` | the k3d cluster: one node, k3s version pinned, HTTP on `127.0.0.1:8090` | [k3d config file](https://k3d.io/stable/usage/configfile/) |
| `platform/` | Traefik with the Gateway API provider, the `public-gateway` Gateway, the CloudNativePG operator | [Traefik Gateway API](https://doc.traefik.io/traefik/reference/install-configuration/providers/kubernetes/kubernetes-gateway/), [CloudNativePG](https://cloudnative-pg.io/documentation/current/) |
| `base/` | the `kb-agent` namespace (`restricted` Pod Security Standard), the `api`, `worker` and `frontend` Deployments, the `migrations` Job, the Postgres cluster with pgvector and its two roles, the HTTP route | [Kustomize](https://kubectl.docs.kubernetes.io/references/kustomize/), [Pod Security Standards](https://kubernetes.io/docs/concepts/security/pod-security-standards/) |
| `overlays/local/` | the images built locally, the `kb-agent.localhost` hostname, a 1 GB database volume, a Mailpit server receiving the worker's emails | [Mailpit](https://mailpit.axllent.org/docs/) |

### Tools

- `kubectl` ([install on Linux](https://kubernetes.io/docs/tasks/tools/install-kubectl-linux/)).
- k3d, from the binary of its [GitHub release](https://github.com/k3d-io/k3d/releases), checked against the release checksums:

```bash
curl -sSLO https://github.com/k3d-io/k3d/releases/download/v5.9.0/k3d-linux-amd64
curl -sSLO https://github.com/k3d-io/k3d/releases/download/v5.9.0/checksums.txt
echo "$(grep '_dist/k3d-linux-amd64$' checksums.txt | cut -d' ' -f1)  k3d-linux-amd64" | sha256sum -c -
sudo install k3d-linux-amd64 /usr/local/bin/k3d
```

### Deploying

From the repository root, with the production images built as in [Production images](#production-images):

```bash
k3d cluster create --config Infra/.k8s/cluster/local.yaml
k3d image import kb-agent/api:local kb-agent/worker:local kb-agent/migrations:local kb-agent/frontend:local --cluster kb-agent

kubectl apply -k Infra/.k8s/platform
kubectl -n cnpg-system rollout status deploy/cloudnative-pg     # the operator must run before the database is created
kubectl apply -f Infra/.k8s/base/namespace.yaml                  # the secrets below live in it
```

The first `apply` of the platform may report that the `Gateway` kind is unknown: k3s installs the Gateway API definitions a few seconds after the cluster starts. Running the command again fixes it.

The packaging never creates secrets: it reads them from Secrets created beforehand, by hand locally. The database has two roles, whose passwords CloudNativePG reads from two `basic-auth` Secrets; the application reads its connection strings, the [Data Protection](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/implementation/key-encryption-at-rest) certificate, the MediatR license key, the object storage credentials and the Valkey connection string from `kb-agent-secrets`. SeaweedFS reads the same credentials from `kb-agent-seaweedfs`, Valkey its password from `kb-agent-valkey`. Values are generated or read from the terminal, never echoed:

```bash
read -rs -p "MediatR license key: " key && echo
migrations=$(openssl rand -hex 24) application=$(openssl rand -hex 24) dir=$(mktemp -d)
s3access=$(openssl rand -hex 12) s3secret=$(openssl rand -hex 24) valkey=$(openssl rand -hex 24)
openssl req -x509 -newkey rsa:2048 -nodes -days 3650 -subj "/CN=kb-agent data protection" \
  -keyout "$dir/key.pem" -out "$dir/cert.pem"

kubectl -n kb-agent create secret generic kb-agent-db-migrations --type=kubernetes.io/basic-auth \
  --from-literal=username=migrations --from-literal=password="$migrations"
kubectl -n kb-agent create secret generic kb-agent-db-application --type=kubernetes.io/basic-auth \
  --from-literal=username=application --from-literal=password="$application"
kubectl -n kb-agent create secret generic kb-agent-secrets \
  --from-literal=MediatR__LicenseKey="$key" \
  --from-literal=ConnectionStrings__Default="Host=kbagent-db-rw;Database=kbagent;Username=application;Password=$application" \
  --from-literal=ConnectionStrings__Migrations="Host=kbagent-db-rw;Database=kbagent;Username=migrations;Password=$migrations" \
  --from-file=DataProtection__CertificatePem="$dir/cert.pem" \
  --from-file=DataProtection__PrivateKeyPem="$dir/key.pem" \
  --from-literal=ObjectStorage__AccessKey="$s3access" \
  --from-literal=ObjectStorage__SecretKey="$s3secret" \
  --from-literal=ConnectionStrings__Valkey="valkey:6379,password=$valkey"
kubectl -n kb-agent create secret generic kb-agent-seaweedfs --from-literal=s3.json="$(printf \
  '{"identities":[{"name":"kb-agent","credentials":[{"accessKey":"%s","secretKey":"%s"}],"actions":["Admin","Read","Write","List","Tagging"]}]}' \
  "$s3access" "$s3secret")"
kubectl -n kb-agent create secret generic kb-agent-valkey --from-literal=password="$valkey"

rm -r "$dir"; unset key migrations application dir s3access s3secret valkey
kubectl apply -k Infra/.k8s/overlays/local
```

The `migrations` Job applies the EF Core migrations as the `migrations` role; it retries while the database is starting. A Job cannot be changed once created, so after rebuilding the `migrations` image it is deleted and applied again:

```bash
kubectl -n kb-agent delete job migrations
kubectl apply -k Infra/.k8s/overlays/local
kubectl -n kb-agent wait --for=condition=complete job/migrations --timeout=5m
```

A cluster created before object storage existed lacks the object storage keys in `kb-agent-secrets` and the `kb-agent-seaweedfs` Secret: create the two keys and the Secret as above (`kubectl -n kb-agent delete secret kb-agent-secrets`, then create it again with every key), then apply the overlay again.

A cluster created before Valkey existed lacks the `ConnectionStrings__Valkey` key in `kb-agent-secrets` and the `kb-agent-valkey` Secret: create them as above, then apply the overlay again.

A database created before the two roles existed must be recreated once (this deletes its data): `kubectl -n kb-agent delete cluster kbagent-db`, then delete its volume (`kubectl -n kb-agent delete pvc -l cnpg.io/cluster=kbagent-db`) and apply the overlay again.

Once the pods are ready, the `web` app is at <http://kb-agent.localhost:8090> and the `admin` app at <http://kb-agent.localhost:8090/admin/>.

```bash
kubectl get pods -A                                   # status of every pod
kubectl -n kb-agent get cluster                       # Postgres cluster status
kubectl -n kb-agent logs deploy/api                   # API output
kubectl -n kb-agent logs deploy/worker                # worker output
kubectl -n kb-agent port-forward svc/mailpit 8025     # emails sent by the worker, at http://localhost:8025
```

After rebuilding an image, import it again and restart its Deployment (`kubectl -n kb-agent rollout restart deploy/api`).

To try a released image, pull it (`docker pull ghcr.io/<owner>/kb-agent/api:X.Y.Z`), import it with `k3d image import`, and set its name and tag in the `images` of `overlays/local/kustomization.yaml`, without committing the change.

Deleting the cluster also deletes its data:

```bash
k3d cluster delete kb-agent
```
