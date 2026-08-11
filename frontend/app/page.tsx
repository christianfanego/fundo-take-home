import ApplicationForm from "@/components/ApplicationForm";

export default function HomePage() {
  return (
    <main className="flex flex-1 items-start justify-center px-4 py-12">
      <section className="w-full max-w-xl">
        <h1 className="text-2xl font-bold tracking-tight text-zinc-900">
          Apply for a loan
        </h1>
        <p className="mt-2 text-sm text-zinc-600">
          Fill in the application below. Submissions are evaluated by the Fundo
          rule engine and, when approved, published to the external customer
          service.
        </p>
        <div className="mt-8">
          <ApplicationForm />
        </div>
      </section>
    </main>
  );
}
