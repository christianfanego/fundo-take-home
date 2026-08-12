"use client";

import { useState, type ChangeEvent, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { formatSsn, sanitizeSsn, SSN_DIGIT_COUNT } from "@/lib/ssn";
import { US_STATES } from "@/lib/states";
import { submitLoanApplication } from "@/lib/submit";

/** Field errors keyed by the form's own field names. */
type FieldErrors = Partial<Record<"firstName" | "lastName" | "address" | "state" | "companyName" | "amount" | "ssn", string>>;

/**
 * Maps a backend 400 error (keyed by the API field names) onto the form's
 * fields. The API only knows `fullName`, `ssn`, `amount`, `state`, `address`
 * and `companyName`; the form splits the name into first/last, so backend
 * name errors surface on the first-name field.
 */
function mapBackendErrors(errors: Record<string, string>): FieldErrors {
  const mapped: FieldErrors = {};
  if (errors.fullName) mapped.firstName = errors.fullName;
  if (errors.ssn) mapped.ssn = errors.ssn;
  if (errors.amount) mapped.amount = errors.amount;
  if (errors.state) mapped.state = errors.state;
  if (errors.address) mapped.address = errors.address;
  if (errors.companyName) mapped.companyName = errors.companyName;
  return mapped;
}

const inputClass =
  "w-full rounded-lg border border-zinc-300 bg-white px-3 py-2 text-zinc-900 placeholder:text-zinc-400 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-200";

const inputErrorClass =
  "w-full rounded-lg border border-red-400 bg-white px-3 py-2 text-zinc-900 focus:border-red-500 focus:outline-none focus:ring-2 focus:ring-red-200";

export default function ApplicationForm() {
  const router = useRouter();

  const [firstName, setFirstName] = useState("");
  const [lastName, setLastName] = useState("");
  const [address, setAddress] = useState("");
  const [state, setState] = useState("");
  const [companyName, setCompanyName] = useState("");
  const [amount, setAmount] = useState("");
  const [ssnDigits, setSsnDigits] = useState("");

  const [errors, setErrors] = useState<FieldErrors>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  function handleSsnChange(event: ChangeEvent<HTMLInputElement>) {
    setSsnDigits(sanitizeSsn(event.target.value));
    setErrors((current) => ({ ...current, ssn: undefined }));
  }

  function handleSsnBlur(event: ChangeEvent<HTMLInputElement>) {
    event.target.value = formatSsn(ssnDigits);
  }

  function validate(): FieldErrors {
    const next: FieldErrors = {};
    if (!firstName.trim()) next.firstName = "First name is required.";
    if (!lastName.trim()) next.lastName = "Last name is required.";
    if (!address.trim()) next.address = "Address is required.";
    if (!state) next.state = "Please select a state.";
    if (!companyName.trim()) next.companyName = "Company name is required.";
    const parsedAmount = Number(amount);
    if (!amount.trim() || !Number.isFinite(parsedAmount) || parsedAmount <= 0) {
      next.amount = "Amount must be greater than zero.";
    }
    if (ssnDigits.length !== SSN_DIGIT_COUNT) {
      next.ssn = "SSN must be 9 digits (XXX-XX-XXXX).";
    }
    return next;
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFormError(null);

    const nextErrors = validate();
    setErrors(nextErrors);
    if (Object.values(nextErrors).some((message) => message !== undefined)) {
      return;
    }

    setSubmitting(true);
    try {
      const result = await submitLoanApplication({
        fullName: `${firstName.trim()} ${lastName.trim()}`,
        ssn: formatSsn(ssnDigits),
        amount: Number(amount),
        state,
        address: address.trim(),
        companyName: companyName.trim(),
      });

      switch (result.kind) {
        case "approved": {
          const { applicationId } = result.response;
          const query = `applicationId=${encodeURIComponent(applicationId)}&amount=${encodeURIComponent(result.response.amount)}`;
          router.push(result.created ? `/approved?${query}` : `/approved?${query}&updated=1`);
          return;
        }
        case "denied":
          router.push(`/denied?reason=${encodeURIComponent(result.reason)}`);
          return;
        case "validation":
          setErrors(mapBackendErrors(result.errors));
          return;
        case "error":
          setFormError(result.message);
          return;
      }
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <form onSubmit={handleSubmit} noValidate className="space-y-5">
      {formError && (
        <div
          role="alert"
          className="rounded-lg border border-red-300 bg-red-50 px-4 py-3 text-sm text-red-800"
        >
          {formError}
        </div>
      )}

      <div className="grid grid-cols-1 gap-5 sm:grid-cols-2">
        <div>
          <label htmlFor="firstName" className="mb-1 block text-sm font-medium text-zinc-700">
            First name
          </label>
          <input
            id="firstName"
            name="firstName"
            type="text"
            autoComplete="given-name"
            value={firstName}
            onChange={(e) => {
              setFirstName(e.target.value);
              setErrors((current) => ({ ...current, firstName: undefined }));
            }}
            className={errors.firstName ? inputErrorClass : inputClass}
            aria-invalid={Boolean(errors.firstName)}
          />
          {errors.firstName && <p className="mt-1 text-sm text-red-600">{errors.firstName}</p>}
        </div>

        <div>
          <label htmlFor="lastName" className="mb-1 block text-sm font-medium text-zinc-700">
            Last name
          </label>
          <input
            id="lastName"
            name="lastName"
            type="text"
            autoComplete="family-name"
            value={lastName}
            onChange={(e) => {
              setLastName(e.target.value);
              setErrors((current) => ({ ...current, lastName: undefined }));
            }}
            className={errors.lastName ? inputErrorClass : inputClass}
            aria-invalid={Boolean(errors.lastName)}
          />
          {errors.lastName && <p className="mt-1 text-sm text-red-600">{errors.lastName}</p>}
        </div>
      </div>

      <div>
        <label htmlFor="address" className="mb-1 block text-sm font-medium text-zinc-700">
          Address
        </label>
        <input
          id="address"
          name="address"
          type="text"
          autoComplete="street-address"
          value={address}
          onChange={(e) => {
            setAddress(e.target.value);
            setErrors((current) => ({ ...current, address: undefined }));
          }}
          className={errors.address ? inputErrorClass : inputClass}
          aria-invalid={Boolean(errors.address)}
        />
        {errors.address && <p className="mt-1 text-sm text-red-600">{errors.address}</p>}
      </div>

      <div className="grid grid-cols-1 gap-5 sm:grid-cols-2">
        <div>
          <label htmlFor="state" className="mb-1 block text-sm font-medium text-zinc-700">
            State
          </label>
          <select
            id="state"
            name="state"
            value={state}
            onChange={(e) => {
              setState(e.target.value);
              setErrors((current) => ({ ...current, state: undefined }));
            }}
            className={errors.state ? inputErrorClass : inputClass}
            aria-invalid={Boolean(errors.state)}
          >
            <option value="">Select a state</option>
            {US_STATES.map(({ code, name }) => (
              <option key={code} value={code}>
                {name}
              </option>
            ))}
          </select>
          {errors.state && <p className="mt-1 text-sm text-red-600">{errors.state}</p>}
        </div>

        <div>
          <label htmlFor="companyName" className="mb-1 block text-sm font-medium text-zinc-700">
            Company name
          </label>
          <input
            id="companyName"
            name="companyName"
            type="text"
            autoComplete="organization"
            value={companyName}
            onChange={(e) => {
              setCompanyName(e.target.value);
              setErrors((current) => ({ ...current, companyName: undefined }));
            }}
            className={errors.companyName ? inputErrorClass : inputClass}
            aria-invalid={Boolean(errors.companyName)}
          />
          {errors.companyName && <p className="mt-1 text-sm text-red-600">{errors.companyName}</p>}
        </div>
      </div>

      <div className="grid grid-cols-1 gap-5 sm:grid-cols-2">
        <div>
          <label htmlFor="amount" className="mb-1 block text-sm font-medium text-zinc-700">
            Requested amount (USD)
          </label>
          <input
            id="amount"
            name="amount"
            type="number"
            min="0"
            step="0.01"
            inputMode="decimal"
            value={amount}
            onChange={(e) => {
              setAmount(e.target.value);
              setErrors((current) => ({ ...current, amount: undefined }));
            }}
            className={errors.amount ? inputErrorClass : inputClass}
            aria-invalid={Boolean(errors.amount)}
          />
          {errors.amount && <p className="mt-1 text-sm text-red-600">{errors.amount}</p>}
        </div>

        <div>
          <label htmlFor="ssn" className="mb-1 block text-sm font-medium text-zinc-700">
            Social Security Number
          </label>
          <input
            id="ssn"
            name="ssn"
            type="text"
            inputMode="numeric"
            autoComplete="off"
            placeholder="XXX-XX-XXXX"
            value={ssnDigits}
            onChange={handleSsnChange}
            onBlur={handleSsnBlur}
            className={errors.ssn ? inputErrorClass : inputClass}
            aria-invalid={Boolean(errors.ssn)}
          />
          <p className="mt-1 text-xs text-zinc-500">
            Format: XXX-XX-XXXX
          </p>
          {errors.ssn && <p className="mt-1 text-sm text-red-600">{errors.ssn}</p>}
        </div>
      </div>

      <button
        type="submit"
        disabled={submitting}
        className="w-full rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-300 disabled:cursor-not-allowed disabled:opacity-60 sm:w-auto"
      >
        {submitting ? "Submitting..." : "Submit application"}
      </button>
    </form>
  );
}
