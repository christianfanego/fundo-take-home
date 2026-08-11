/**
 * Loan application submission over the Next.js rewrites() proxy.
 *
 * The backend contract (design D2, user-confirmed):
 *   201 -> new application approved, body { applicationId, amount, status: "Approved" }
 *   200 -> existing application updated, same body
 *   422 -> denied by a rule, body { decision: "Denied", reason }
 *   400 -> invalid input, body { errors: { field: message } }
 */

export interface LoanApplicationPayload {
  fullName: string;
  ssn: string;
  amount: number;
  state: string;
  address: string;
  companyName: string;
}

export interface ApprovalResponse {
  applicationId: string;
  amount: number;
  status: "Approved";
}

export type SubmitResult =
  | { kind: "approved"; created: boolean; response: ApprovalResponse }
  | { kind: "denied"; reason: string }
  | { kind: "validation"; errors: Record<string, string> }
  | { kind: "error"; message: string };

const SUCCESS_STATUS_CODES = new Set([200, 201]);

/** Posts a loan application to /api/loan-applications (proxied to :5199). */
export async function submitLoanApplication(
  payload: LoanApplicationPayload
): Promise<SubmitResult> {
  let response: Response;
  try {
    response = await fetch("/api/loan-applications", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload),
    });
  } catch {
    return {
      kind: "error",
      message: "Could not reach the loan service. Make sure the backend is running, then try again.",
    };
  }

  if (SUCCESS_STATUS_CODES.has(response.status)) {
    const body = (await readJson(response)) as Partial<ApprovalResponse> | null;
    if (!body || typeof body.applicationId !== "string" || typeof body.amount !== "number") {
      return { kind: "error", message: "The loan service returned an unexpected response. Please try again." };
    }
    return {
      kind: "approved",
      created: response.status === 201,
      response: { applicationId: body.applicationId, amount: body.amount, status: "Approved" },
    };
  }

  if (response.status === 422) {
    const body = (await readJson(response)) as Partial<{ reason: string }> | null;
    return {
      kind: "denied",
      reason: typeof body?.reason === "string" && body.reason.length > 0 ? body.reason : "Application not approved.",
    };
  }

  if (response.status === 400) {
    const body = (await readJson(response)) as Partial<{ errors: Record<string, string> }> | null;
    return { kind: "validation", errors: body?.errors ?? {} };
  }

  return {
    kind: "error",
    message: `The loan service returned an unexpected status (${response.status}). Please try again.`,
  };
}

async function readJson(response: Response): Promise<unknown> {
  try {
    return await response.json();
  } catch {
    return null;
  }
}
