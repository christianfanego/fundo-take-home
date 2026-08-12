import type { Metadata } from "next";
import Link from "next/link";

export const metadata: Metadata = {
  title: "Application Approved — Fundo",
};

function formatCurrency(value: number): string {
  return new Intl.NumberFormat("en-US", {
    style: "currency",
    currency: "USD",
    maximumFractionDigits: 2,
  }).format(value);
}

export default async function ApprovedPage(props: PageProps<"/approved">) {
  const query = await props.searchParams;
  const applicationId = typeof query.applicationId === "string" ? query.applicationId : null;
  const rawAmount = typeof query.amount === "string" ? Number(query.amount) : null;
  const amount = rawAmount !== null && Number.isFinite(rawAmount) ? formatCurrency(rawAmount) : null;
  const isUpdate = query.updated === "1";

  return (
    <main className="flex flex-1 items-center justify-center px-4 py-12">
      <section className="w-full max-w-md rounded-2xl border border-zinc-200 bg-white p-8 text-center shadow-sm">
        <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-full bg-green-100 text-2xl text-green-700">
          ✓
        </div>
        <h1 className="mt-4 text-2xl font-bold tracking-tight text-zinc-900">Application Approved</h1>
        {isUpdate ? (
          <p className="mt-2 text-sm font-medium text-blue-700">
            Your existing application has been updated
          </p>
        ) : (
          <p className="mt-2 text-sm text-zinc-600">Your loan application was approved.</p>
        )}
        <dl className="mt-6 space-y-3 rounded-xl bg-zinc-50 p-4 text-left">
          <div className="flex items-center justify-between gap-4">
            <dt className="text-sm text-zinc-500">Application ID</dt>
            <dd className="font-mono text-sm font-medium text-zinc-900">{applicationId ?? "—"}</dd>
          </div>
          <div className="flex items-center justify-between gap-4">
            <dt className="text-sm text-zinc-500">Requested amount</dt>
            <dd className="text-sm font-medium text-zinc-900">{amount ?? "—"}</dd>
          </div>
          <div className="flex items-center justify-between gap-4">
            <dt className="text-sm text-zinc-500">Status</dt>
            <dd className="text-sm font-semibold text-green-700">Approved</dd>
          </div>
        </dl>
        <div className="mt-6 flex flex-col items-center gap-3">
          <Link
            href="/"
            className="inline-block rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-blue-700"
          >
            Submit another application
          </Link>
          <Link
            href="/"
            className="text-sm text-zinc-500 hover:text-zinc-700"
          >
            Close
          </Link>
        </div>
      </section>
    </main>
  );
}
