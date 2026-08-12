---
title: Fundo Loan Application Walkthrough
style: minimal
aspect: 16:9
duration: 120
mode: autonomous
---

# Fundo Loan Application — Walkthrough Video

A walkthrough of the Fundo loan application flow demonstrating all 4 scenarios:
1. Approved application
2. Denial by NY state
3. Denial by blacklisted SSN
4. Returning customer updating existing records
5. External service receiving the data

## Scenes

### Scene 1 — Title (0-5s)
"Fundo — Loan Application" with subtitle "Full-Stack .NET + Next.js Take-Home"

### Scene 2 — Approved Application (5-25s)
Show the form being filled: name, address, state CA, company, amount, SSN.
Then show /approved page with application ID and "Approved" status.

### Scene 3 — Denial by NY State (25-45s)
Show form with state = New York.
Then show /denied page with "State not supported".

### Scene 4 — Denial by Blacklist (45-65s)
Show form with blacklisted SSN.
Then show /denied page with "SSN on blacklist".

### Scene 5 — Returning Customer (65-90s)
Show same SSN submitted again with different amount.
Then show /approved with "Your existing application has been updated".

### Scene 6 — External Service (90-110s)
Show the mock service JSON with 1 record, lastEventType: "updated".
Show terminal: 54/54 tests passing.

### Scene 7 — Closing (110-120s)
"Autor: Christian Fanego" and project details.
