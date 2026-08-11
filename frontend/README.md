# Fundo — Frontend

Next.js 16 (App Router, TypeScript, Tailwind v4) frontend for the Fundo loan
application flow.

- `app/` — routes: `/` (application form), `/approved`, `/denied`
- `components/ApplicationForm.tsx` — client form with masked SSN + validation
- `lib/` — SSN helpers, state list, submit logic
- `next.config.ts` — `rewrites()` proxy: `/api/*` → `http://localhost:5199`

## Run

```bash
npm install
npm run dev
```

The backend and the external mock must be running first — see the
[repo-root README](../README.md) for the full three-terminal setup and demo
scenarios.

## Checks

```bash
npm run lint
npx tsc --noEmit
npm run build
```
