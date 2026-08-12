# Fundo — Loan Application

End-to-end loan application flow: a Next.js form submits applications to a
.NET rule engine that approves or denies them, persists approved applications
transactionally, and publishes a background event over HTTP to an external
customer service.

## Demo Video

[Watch the walkthrough video on Google Drive](https://drive.google.com/file/d/1_gTRSOsaMZpwkpaxumtYmF_1UmQswJMJ/view?usp=sharing)

## What this is

- **`frontend/`** — Next.js 16 (App Router) loan application form with
  formatted SSN input, result pages (`/approved`, `/denied`), and an `/api/*`
  proxy to the backend (no CORS needed).
- **`src/Fundo.Api`** — thin HTTP shell (port **5199**) exposing
  `POST /api/loan-applications`.
- **`src/Fundo.{Domain,Application,Infrastructure}`** — rule engine, loan
  service, and persistence (SQLite via EF Core) behind inward-only dependencies.
- **`ExternalMock/`** — dev-only mock of the external customer service (port
  **5198**) that consumes the background events.
- **`tests/Fundo.Tests`** — 54 xUnit tests (unit + WebApplicationFactory
  integration).

See [ARCHITECTURE.md](ARCHITECTURE.md) for how the pieces fit together.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) — the repo
  pins **10.0.302** via `global.json` (rollForward `latestPatch`).
- Node.js **26** (with npm) for the frontend.

## Run it locally (≈3 minutes, three terminals)

**Terminal 1 — backend (port 5199)**

```bash
dotnet run --project src/Fundo.Api
```

On startup it creates `src/Fundo.Api/fundo.db` (SQLite, `EnsureCreated`) and
seeds the SSN blacklist. Keep this terminal running.

**Terminal 2 — external mock service (port 5198)**

```bash
dotnet run --project ExternalMock
```

Stores customer records in `ExternalMock/customers.json` (created on first
event). Keep it running.

**Terminal 3 — frontend (port 3000)**

```bash
cd frontend
npm install        # first time only
npm run dev
```

Open <http://localhost:3000> and submit an application.

> **Note**: always start the backend with `dotnet run --project src/Fundo.Api`.
> Running `dotnet run` from the repo root changes the app's content root and
> the database file ends up somewhere unexpected. The same applies to the mock.

## Try it — demo scenarios

| Scenario | What to type | Expected result |
|---|---|---|
| New application approved | Name anything, state **California (CA)**, amount e.g. `10000`, SSN **111-22-3333** | `/approved` with application ID, amount, **Approved** |
| Returning customer (updated) | Same as above with SSN **111-22-3333** again | `/approved` with **"Your existing application has been updated"** |
| Denied — state rule | State **New York (NY)**, SSN **444-55-6666** | `/denied` with **"State not supported"** |
| Denied — blacklist rule | Any state, SSN **777-88-9999** | `/denied` with **"SSN on blacklist"** |
| Invalid input | Leave state empty, or type a partial SSN | Inline validation errors, nothing submitted |

The SSN field accepts 9 digits and formats them as `XXX-XX-XXXX` on blur.

## How it works (30 seconds)

1. The form posts to `/api/loan-applications`, which `rewrites()` proxies to
   the backend on `:5199`.
2. The backend validates the payload, then the rule engine evaluates every
   registered rule (New York, blacklist).
3. **Denied** → `422` with the reason; the frontend shows `/denied?reason=…`
   with the reason verbatim. Nothing is persisted.
4. **Approved** → customer, application, and an outbox event row are written
   in **one transaction**; the response is `201` (new) or `200` (updated).
   The frontend shows `/approved` (a `200` adds the returning-customer message).
5. A background poller picks up the outbox row and dispatches it to the
   external mock (`POST /customers` for new, `PUT /customers/{id}` for
   updated), retrying up to 5 times with exponential backoff.

## Run the tests

**Backend (54 tests):**

```bash
dotnet test Fundo.sln
```

**Frontend checks** (automated UI tests are intentionally out of scope for
this slice — the frontend is verified with these gates plus a manual
walkthrough):

```bash
cd frontend
npm run lint
npx tsc --noEmit
npm run build
```

## Project structure

```
fundo-take-home/
├── global.json              # SDK pin 10.0.302
├── Fundo.sln
├── README.md / ARCHITECTURE.md
├── src/
│   ├── Fundo.Domain/        # entities, value object, rule engine, ports
│   ├── Fundo.Application/   # loan application service, outbox dispatch port
│   ├── Fundo.Infrastructure/ # EF Core + SQLite store, outbox poller, HTTP client
│   └── Fundo.Api/           # controllers + composition root (port 5199)
├── ExternalMock/            # dev external customer service (port 5198)
├── tests/Fundo.Tests/       # xUnit unit + integration tests
└── frontend/                # Next.js 16 app (port 3000)
```

## Notes

- **Database**: SQLite dev file, schema created with `EnsureCreated()` — there
  are no EF migrations by design (see trade-offs in ARCHITECTURE.md).
- **Blacklist**: seeded at startup (`777-88-9999`), idempotent.
- **Outbox**: at-least-once delivery; the mock upserts by SSN, so redelivered
  events are safe.
- **Ports**: backend `5199`, mock `5198`, frontend `3000`.
