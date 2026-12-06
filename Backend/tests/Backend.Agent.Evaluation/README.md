# Agent evaluation

Measures how well the agent answers, with the real model: it ingests a synthetic corpus, asks the question of every case in a new conversation, has a judge model check the answers, and compares the metrics with the accepted baseline of the model. It is run by hand, never in CI, because every run is paid with real model calls.

## What it needs

- The corpus and the cases, which are private: they are read from `.claude/project-rules/kb-agent/evaluation/`, the rules submodule (setup in `.claude/README.md`), and are never committed to this repository.
- Docker running: Postgres and the BGE-M3 embedding server start as containers for the run. The first run downloads the model (about 2.3 GB) into the Docker volume `kb-agent-evaluation-models`, kept for later runs.
- An Anthropic key of the project, in the user secrets (never in the repository):

```bash
dotnet user-secrets set "Evaluation:AnthropicApiKey" "<key>" --project Backend/tests/Backend.Agent.Evaluation
```

## Running

From the repository root:

```bash
# every case, on the default model of appsettings.json
dotnet run --project Backend/tests/Backend.Agent.Evaluation

# a few cases only, to try a change cheaply
dotnet run --project Backend/tests/Backend.Agent.Evaluation -- --Evaluation:CaseIds=present-probation-period,absent-ceo-salary

# another model of the catalog, and its result accepted as the new baseline
dotnet run --project Backend/tests/Backend.Agent.Evaluation -- --Evaluation:ModelId=claude-sonnet-5-5 --Evaluation:AcceptBaseline=true
```

| Setting | Meaning |
|---|---|
| `Evaluation:ModelId` | the catalog model the agent answers with |
| `Evaluation:JudgeModelId` | the catalog model that checks the expected facts |
| `Evaluation:CaseIds` | the cases to run, separated by commas; every case when empty |
| `Evaluation:MaxCostUsd` | the estimated cost of the answers after which the run stops before the next case |
| `Evaluation:AcceptBaseline` | whether the report replaces the baseline of the model; only a run of every case can |

The report of every run is written to `Backend/artifacts/evaluation/`, also when the run stops early, as Markdown and JSON. Only a complete run is compared with the baseline of its model, kept in `Backend/artifacts/evaluation/baselines/`: baselines stay on the machine that accepted them and are never committed, so a new machine accepts its own first. A regression beyond the thresholds of `EvaluationThresholds.cs` is flagged in the report and must be justified in the pull request.

## Private files

- `corpus/`: the synthetic documents, as text sources in one folder per file extension; PDF and Word files are generated from them at every run. PDF sources are in English only, since the standard PDF fonts have no accented letters.
- `cases.json`: the cases, each with its category, question, expected facts and expected sources.
