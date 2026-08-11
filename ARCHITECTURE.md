# Architecture — Fundo Loan Application

One page on how the system is structured, how the important pieces behave,
and the trade-offs that were made deliberately.

## Project structure and responsibilities

Dependencies point **inward**: `Domain` knows nothing about the outside world,
`Application` orchestrates, `Infrastructure` implements persistence and I/O,
`Api` is a thin HTTP shell.

```
┌──────────────┐  HTTP  ┌──────────────────────────┐
│   frontend   │ ─────► │  Fundo.Api (5199)        │
│  (Next.js)   │        │  controller + composition│
└──────────────┘        │  root (DI wiring only)   │
                        └───────────┬──────────────┘
                                    │
                        ┌───────────▼──────────────┐
                        │  Fundo.Application       │
                        │  LoanApplicationService  │
                        └───────────┬──────────────┘
                                    │
              ┌─────────────────────┼─────────────────────┐
              ▼                     ▼                     ▼
   ┌──────────────────┐  ┌──────────────────┐  ┌──────────────────┐
   │  Fundo.Domain    │  │ Fundo.Infrastr.  │  │ ExternalMock     │
   │  rule engine,    │  │ EF Core + SQLite,│  │ (5198) dev mock  │
   │  entities, ports │  │ outbox poller,   │  │ JSON-file store  │
   └──────────────────┘  │ HTTP client      │  └──────────────────┘
                         └──────────────────┘
```

| Project | Responsibility |
|---|---|
| `Fundo.Domain` | Entities (`Customer`, `LoanApplication`, `OutboxMessage`), the validated `LoanApplicationRequest` value object, the `RuleEngine` + `ILoanRule`, and the **ports** the rest of the system depends on (`ISsnBlacklist`, `ILoanApplicationStore`, `IOutboxWriter`). Zero external dependencies. |
| `Fundo.Application` | `LoanApplicationService` — the submit use case: run the rules, then either report the denial or persist via the store port. Owns the `IDispatchOutbox` port. |
| `Fundo.Infrastructure` | EF Core `FundoDbContext` (unit of work), the SQLite `LoanApplicationStore`, `SsnBlacklist` + startup seeder, the `OutboxPollerService` background worker, and `ExternalServiceClient` (HTTP to the mock). |
| `Fundo.Api` | `Program.cs` composition root + one thin controller. No business logic. |
| `frontend` | Client form (masked SSN, required state), result pages, `rewrites()` proxy to the backend. |

## Request flow

```
POST /api/loan-applications { fullName, ssn, amount, state }
  → validate (400 + field errors if invalid, nothing persisted)
  → RuleEngine evaluates ALL ILoanRule entries
  → any denial → 422 { decision: "Denied", reason } (nothing persisted)
  → approved → Store.Submit:
      upsert Customer by unique SSN
      insert/update LoanApplication
      enqueue OutboxMessage(eventType: created|updated)
      ONE SaveChanges  ── the whole submit commits or rolls back together
  → 201 (new) | 200 (updated)  { applicationId, amount, status: "Approved" }
```

The created-vs-updated signal is the **HTTP status code** — that is what the
frontend uses to show the returning-customer message.

## Rule engine — and how to add a rule

`RuleEngine` evaluates every registered `ILoanRule` and denies the application
if **any** rule denies (first denial wins; all rules still evaluate). Each
rule is a small class with a name and an `Evaluate(LoanApplicationRequest)`:

```csharp
public sealed class DenyIfNewYorkRule : ILoanRule
{
    public string RuleName => "DenyIfNewYork";
    public RuleResult Evaluate(LoanApplicationRequest r) =>
        r.State == "NY" ? RuleResult.Denied("State not supported") : RuleResult.Approved();
}
```

**Adding a rule = one new class + one DI registration** in `Fundo.Api/Program.cs`:

```csharp
builder.Services.AddScoped<ILoanRule, MyNewRule>();
```

No engine or existing-rule changes (Open/Closed). Rules read only the validated
request and the `ISsnBlacklist` port — never EF or the database directly.

## Background event — outbox, at-least-once

When an application is approved, an `OutboxMessage` row is written in the
**same transaction** as the customer and application rows. A
`BackgroundService` polls unprocessed rows every 5 seconds and dispatches each
over HTTP to the external service:

- `created` → `POST /customers`
- `updated` → `PUT /customers/{id}`
- `ProcessedAt` is set **only on a 2xx** response; up to 5 attempts with
  exponential backoff (1 → 2 → 4 → 8 → 16 s); exhausted rows stay unprocessed
  and logged for visibility.

This is **at-least-once** delivery: a crash after send-but-before-ack leaves
the row unprocessed and it is delivered again. The mock absorbs duplicates by
**upserting by SSN**, so redelivery converges to one customer record. (In
production you would typically pair this with a broker or an idempotency key;
see trade-offs.)

## Transaction handling

The `FundoDbContext` is the unit of work. Customer + application + outbox are
saved with a **single `SaveChanges`**, so EF wraps all three in one SQLite
transaction. If any insert fails, all three roll back — no half-saved
customer, no orphan application, no phantom event. Denied and invalid
submissions never touch the database.

## Frontend

- `rewrites()` in `next.config.ts` proxies `/api/*` → `http://localhost:5199`
  so the browser never deals with CORS.
- The SSN field keeps digits-only state and masks all but the last four while
  typing; the **full** value is submitted. Masking is display-only UX, never a
  security boundary — in production this app must be served over HTTPS.
- Client-side validation mirrors the API contract (required fields, SSN
  `XXX-XX-XXXX`, amount > 0); the API is still the source of truth and its
  `400` errors map back onto the form inline.
- Result pages are server components reading the async `searchParams`:
  `/approved?applicationId=&amount=(&updated=1)` and `/denied?reason=…`
  (reason rendered verbatim).

## Trade-offs (and what was deliberately left out)

| Decision | Why | What it costs |
|---|---|---|
| **SQLite instead of Postgres** | Zero external setup — the demo runs from a single `dotnet run`; real transactions (unlike EF InMemory) for honest integration tests. | SQLite is not a production OLTP store; the store port isolates the swap to one implementation + connection string. |
| **EF outbox instead of a broker** | Minimal infrastructure; "publishing is part of the unit of work" is satisfied by a same-transaction row; at-least-once + idempotent consumer. | Polling adds latency (≤5 s) and the poller is single-instance. A broker or CDC would scale out. |
| **`EnsureCreated()` instead of EF migrations** | No migration pipeline to run or review for a greenfield demo; schema is created at startup. | Any schema change requires recreating the dev DB — fine here, wrong for shared environments. |
| **No frontend automated tests** | Slice budget: 49 backend tests cover the contract; the UI is verified with lint + type-check + build + a documented manual walkthrough. | Regressions in form logic would need Playwright/vitest later. |
| **Single-repo dev setup (3 local processes)** | Copy-paste run in ≤5 minutes, no Docker/CI complexity. | Not a deployment topology; a real rollout needs hosting, config, and CI. |
| **Polling instead of push** | Deterministic, retryable, and trivially testable with the poller disabled in tests. | 5 s delivery latency; no real-time guarantees. |
| **No auth, logging pipeline, or telemetry** | Out of scope for the take-home. | A production loan service obviously needs all three. |

Everything else — the rule engine registry, the 201/200/422/400 HTTP contract,
the returning-customer upsert, the masked SSN form — follows the design in the
SDD artifacts for this change (`loan-application-flow`).
