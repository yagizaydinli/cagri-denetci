# Çağrı Denetçi: AI quality auditor for bank call centers

[![CI](https://github.com/yagizaydinli/cagri-denetci/actions/workflows/ci.yml/badge.svg)](https://github.com/yagizaydinli/cagri-denetci/actions/workflows/ci.yml)

Scores Turkish bank call center conversations against a compliance and quality rubric. Every violation must be backed by a verbatim quote from the transcript, and code checks that the quote really exists.

> **Status: work in progress.** The foundation, the rubric, the output contract and the validation layers are done. The LLM and speech-to-text steps are not connected yet. See the roadmap below.

## How it works

```mermaid
flowchart LR
    A[Call recording] --> B[Speech to text]
    B --> C[PII masking]
    C --> D[LLM evaluator]
    D --> E{JSON Schema<br/>valid?}
    E -- no --> D
    E -- yes --> F{Quotes exist<br/>in transcript?}
    F -- no --> D
    F -- yes --> G[Deterministic<br/>scoring in C#]
    G --> H[Dashboard]
```

## Design decisions

- **The LLM judges, the code scores.** The model only returns `uygun` (compliant), `ihlal` (violation) or `uygulanamaz` (not applicable) per criterion. Weights and the final score are computed in C#, so the same verdicts always give the same score.
- **No evidence, no violation.** A violation needs a segment number and a verbatim quote. Invented quotes are rejected by code, not by another model.
- **Two validation layers.** JSON Schema checks the shape; domain rules check what a schema cannot express.
- **Critical violations override the score.** If an agent asks for a card PIN, the call fails regardless of everything else.
- **Contract drift is tested.** Tests fail if the schema, the C# types and the rubric stop agreeing.

Example: in the [sample call](tests/CagriDenetci.Tests/Ornekler/transkript-kart-kaybi.json) the agent does everything right except asking for the customer's card PIN. Score: 65 / 85 = 76.5%, verdict: **failed**.

All calls in this repository are synthetic. The bank and the people are fictional.

## Tech stack

C# / .NET 10 · ASP.NET Core · PostgreSQL + pgvector · Redis · OpenTelemetry + Aspire Dashboard · Docker Compose · xUnit · GitHub Actions

## Run locally

Requires the .NET 10 SDK and Docker.

```powershell
Copy-Item .env.example .env
docker compose up -d
dotnet run --project src/CagriDenetci.Api      # http://localhost:5068/health/ready
dotnet run --project src/CagriDenetci.Worker
```

Traces, logs and metrics: http://localhost:18888

## Tests

```powershell
dotnet test                                    # all tests, Docker required
dotnet test --filter "Kategori!=Entegrasyon"   # unit tests only
```

## Roadmap

- [x] Solution structure, health checks, observability
- [x] Rubric, JSON Schema contract, validation and scoring
- [x] CI with unit and integration tests
- [ ] LLM client with retry, fallback and cost tracking
- [ ] Synthetic labelled calls and audio
- [ ] Speech to text and PII masking
- [ ] Evaluator and first precision/recall report
- [ ] React + TypeScript dashboard
- [ ] Azure deployment

Detailed plan and step-by-step notes are in Turkish: [PLAN.md](PLAN.md), [docs/OGRENME_NOTLARI.md](docs/OGRENME_NOTLARI.md).
