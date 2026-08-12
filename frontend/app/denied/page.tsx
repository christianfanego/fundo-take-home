import type { Metadata } from "next";
import Link from "next/link";

export const metadata: Metadata = {
  title: "Application Not Approved — Fundo",
};

export default async function DeniedPage(props: PageProps<"/denied">) {
  const query = await props.searchParams;
  const reason = typeof query.reason === "string" ? query.reason : null;

  return (
    <main className="flex flex-1 items-center justify-center px-4 py-12">
      <section className="w-full max-w-md rounded-2xl border border-zinc-200 bg-white p-8 text-center shadow-sm">
        <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-full bg-red-100 text-2xl text-red-700">
          ✕
        </div>
        <h1 className="mt-4 text-2xl font-bold tracking-tight text-zinc-900">
          Application Not Approved
        </h1>
        {reason ? (
          <>
            <p className="mt-2 text-sm text-zinc-600">Reason for denial:</p>
            {/* Rendered verbatim from the API's denial reason. */}
            <p className="mt-1 rounded-lg bg-red-50 px-4 py-3 text-base font-medium text-red-800">
              {reason}
            </p>
          </>
        ) : (
          <p className="mt-2 text-sm text-zinc-600">
            Your application could not be approved.
          </p>
        )}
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
