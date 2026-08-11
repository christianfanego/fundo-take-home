using System.Text.RegularExpressions;

namespace Fundo.Domain;

/// <summary>
/// Immutable value object capturing a validated loan application submission.
/// </summary>
public sealed class LoanApplicationRequest
{
    public const string SsnPattern = @"^\d{3}-\d{2}-\d{4}$";

    private static readonly Regex SsnRegex = new(SsnPattern, RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public string FullName { get; }
    public string Ssn { get; }
    public decimal Amount { get; }
    public string State { get; }
    public string Address { get; }
    public string CompanyName { get; }

    private LoanApplicationRequest(string fullName, string ssn, decimal amount, string state, string address, string companyName)
    {
        FullName = fullName;
        Ssn = ssn;
        Amount = amount;
        State = state;
        Address = address;
        CompanyName = companyName;
    }

    /// <summary>
    /// Validates a submission and, on success, produces a normalized request.
    /// </summary>
    /// <param name="fullName">Applicant full name (required).</param>
    /// <param name="ssn">SSN in XXX-XX-XXXX format (required).</param>
    /// <param name="amount">Requested amount, strictly positive (required).</param>
    /// <param name="state">Two-letter state code (required).</param>
    /// <param name="address">Applicant address (required).</param>
    /// <param name="companyName">Applicant company name (required).</param>
    /// <param name="request">The normalized request on success, otherwise null.</param>
    /// <param name="errors">Field-level validation errors keyed by field name.</param>
    public static bool TryCreate(
        string? fullName,
        string? ssn,
        decimal amount,
        string? state,
        string? address,
        string? companyName,
        out LoanApplicationRequest? request,
        out IReadOnlyDictionary<string, string> errors)
    {
        var errorMap = new Dictionary<string, string>();

        if (string.IsNullOrWhiteSpace(fullName))
        {
            errorMap["fullName"] = "Full name is required.";
        }

        if (string.IsNullOrWhiteSpace(ssn))
        {
            errorMap["ssn"] = "SSN is required.";
        }
        else if (!SsnRegex.IsMatch(ssn))
        {
            errorMap["ssn"] = "SSN must be in XXX-XX-XXXX format.";
        }

        if (amount <= 0)
        {
            errorMap["amount"] = "Amount must be greater than zero.";
        }

        if (string.IsNullOrWhiteSpace(state))
        {
            errorMap["state"] = "State is required.";
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            errorMap["address"] = "Address is required.";
        }

        if (string.IsNullOrWhiteSpace(companyName))
        {
            errorMap["companyName"] = "Company name is required.";
        }

        if (errorMap.Count > 0)
        {
            request = null;
            errors = errorMap;
            return false;
        }

        request = new LoanApplicationRequest(
            fullName!.Trim(),
            ssn!.Trim(),
            amount,
            state!.Trim().ToUpperInvariant(),
            address!.Trim(),
            companyName!.Trim());
        errors = new Dictionary<string, string>();
        return true;
    }
}
