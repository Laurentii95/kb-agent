# kb-agent

**kb-agent** (knowledge base agent) is an AI agent that provides information based on the documents its users upload. Companies, teams and individuals use it through two web apps: one for users, where they upload documents and ask the assistant questions, and one for administrators, where they manage their organization.

Upload your documents once (contracts, manuals, internal procedures), and from then on you can ask questions as you would ask an experienced colleague. The assistant searches the documents and answers with references to the passages it used, so every answer can be checked. Each person gets answers based only on the documents they are authorized to access.

Besides document upload, kb-agent offers fine-grained management of users and access: two-factor authentication, separate workspaces for each organization, roles and permissions, an activity log and spending limits. Each organization can configure the AI providers it prefers: Claude (Anthropic), GPT (OpenAI) and Gemini (Google). It is built with .NET, Angular and PostgreSQL, and deployed on Kubernetes.

kb-agent is under development: it already works from upload to answer, but features may change between versions.

## Features

- **Cited answers.** The agent decides what to search for, reads the relevant passages, compares sources and cites the ones it uses. When your documents don't contain the answer, it says so.
- **Permission-aware search.** Hybrid vector and full-text search only covers collections you can read. Access is also enforced in the database, with row-level security.
- **Live ingestion progress.** A background worker extracts text, detects the language, splits documents into chunks and embeds them, while the UI shows each file's progress until it's ready.
- **Built for teams.** Signing up gives you your own workspace, and you can create more. Invite members, assign roles, transfer ownership and review changes in the audit trail.
- **Bring your own key.** Each workspace connects its own Anthropic, OpenAI or Google Gemini API keys, stored encrypted. Admins choose which models are available, who can use them and how much each member can spend per month.
- **Self-hosted embeddings.** The embedding model runs alongside the application, so your documents are never sent to any external service other than the LLM provider your workspace has chosen.
- **Secure sign-in.** Email confirmation, two-factor authentication with recovery codes, and account lockout.
- **Four languages.** The UI, emails and error messages are available in English, Italian, German and Spanish, and the agent replies in your language.

## Architecture

```mermaid
flowchart TB
  subgraph apps["Angular apps"]
    web["web<br/>chat, documents"]
    admin["admin<br/>workspaces, members, AI models"]
  end

  api["API<br/>ASP.NET Core + SignalR"]
  worker["Worker<br/>ingestion, emails"]

  subgraph shared["Shared services"]
    postgres[("PostgreSQL<br/>pgvector, job queue")]
    valkey[("Valkey<br/>real-time backplane")]
    storage[("S3-compatible<br/>object storage")]
    embeddings["Embedding server<br/>BGE-M3"]
  end

  llm["LLM providers<br/>Anthropic, OpenAI, Gemini"]
  smtp["SMTP server"]

  apps --> api
  api --> shared
  worker --> shared
  api --> llm
  worker --> smtp
```

| Component | What it does |
|---|---|
| `web`, `admin` | Angular apps: `web` is where users upload documents and chat with the assistant; `admin` manages workspaces, members, invitations, AI providers and models, and the activity log |
| API | Serves both apps, handles sign-in, runs the agent and pushes real-time updates over SignalR |
| Worker | Processes background jobs: document ingestion and outgoing email |
| PostgreSQL | Stores application data and powers vector search, full-text search and the job queue |
| Valkey | Relays real-time updates so they reach clients connected to any API instance |
| Object storage | Holds uploaded files (SeaweedFS locally, any S3-compatible service in production) |
| Embedding server | Runs the BGE-M3 model with Hugging Face Text Embeddings Inference |

## Tech stack

| Area | Technologies |
|---|---|
| Backend | .NET, ASP.NET Core, EF Core, MediatR, Microsoft.Extensions.AI, SignalR |
| Data | PostgreSQL with pgvector, Valkey, S3-compatible object storage |
| Frontend | Angular, Angular Material, ngx-translate |
| Infrastructure | Docker, Kubernetes, GitHub Actions, OpenTelemetry |

## Getting started

You'll need Docker, the .NET SDK version pinned in `Backend/global.json` and the Node.js version in `Frontend/.nvmrc`.

1. Set up your local secrets (a one-time step): follow [Prerequisites](Infra/README.md#prerequisites).
2. Start the backing services, the API and the worker:

   ```bash
   docker compose -f Infra/.docker/compose.yml up -d
   ```

3. Start the apps:

   ```bash
   cd Frontend
   npm ci
   npm run start:web     # http://localhost:4200
   npm run start:admin   # http://localhost:4201/admin/
   ```

4. Create an account in `admin`. Confirmation emails land in Mailpit at <http://localhost:8025>. Then add an API key for an LLM provider and enable a model. In `web`, create a collection, upload a document and ask your first question.

For debugging, observability and running on a local Kubernetes cluster, see [Infra/README.md](Infra/README.md).

## Configuration

All settings ship with working defaults, except secrets: see [Secrets](Infra/README.md#secrets) for the full list. LLM provider keys aren't part of the configuration: each workspace owner adds them in the `admin` app.

## Repository layout

```text
Backend/    .NET solution: API, worker, agent, domain, infrastructure and tests
Frontend/   Angular workspace: the web and admin apps and their libraries
Infra/      Dockerfiles, the local Docker Compose stack and Kubernetes manifests
.github/    CI and release workflows
```

## Development

```bash
dotnet test Backend/Backend.slnx                 # backend tests (requires Docker)
cd Frontend && npm run test && npm run lint      # frontend tests and lint
```

- To format code, run `dotnet format Backend/Backend.slnx`, and `npx prettier --write .` from `Frontend`.
- Answer quality is tracked with an evaluation set: see [Backend/tests/Backend.Agent.Evaluation](Backend/tests/Backend.Agent.Evaluation/README.md).

## Versioning and releases

- All components share a single version number, following [Semantic Versioning](https://semver.org/). Every build also reports the commit it was built from.
- A GitHub Actions workflow cuts each release: it updates [CHANGELOG.md](CHANGELOG.md), tags the commit as `vX.Y.Z`, and publishes the `api`, `worker`, `frontend` and `migrations` images to GitHub Container Registry, tagged with the version.
